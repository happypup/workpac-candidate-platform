# Part 2 — The Job-Applications C# API

Part 1 ([ARCHITECTURE.md](./ARCHITECTURE.md)) split the platform into services.
This is one of them — the **Applications Service** — fleshed out as a concrete,
production-grade **C# Web API** and backed by a working prototype in
[`src/`](./src), infrastructure in [`infra/`](./infra), and pipelines in
[`azure-pipelines/`](./azure-pipelines).

It owns `JobApplication`, `StatusHistory`, and `Placement` — the **single write
path** for applications. The frame that drives every decision below: this is a
**state machine over one aggregate**, not CRUD with a status column.

## Responsibilities

| Does | Doesn't |
|---|---|
| Submit (the one write path that creates an application) | Match candidates to jobs (Part 1's Matching service) |
| Advance the funnel; off-ramp (reject/withdraw) | Own Candidate or Job data (soft refs only) |
| Place → snapshot a `Placement` from the Job's rates | Call payroll/notifications directly (events only) |
| Append `StatusHistory`; publish domain events | Hold the general pool (that's `Availability` on Candidate) |

## The funnel state machine

The legal moves live in **one place** — [`StatusTransitions`](./src/Domain/JobApplications/StatusTransitions.cs) —
which is the whole reason the API exposes a single transitions sub-resource
rather than a method per step. Responses return `allowedTransitions` so clients
never hard-code this.

```mermaid
stateDiagram-v2
    [*] --> Submitted: submit
    Submitted --> Screening
    Screening --> Mobilisation
    Mobilisation --> Placed: eligibility guard
    Submitted --> Rejected
    Screening --> Rejected
    Mobilisation --> Rejected
    Submitted --> Withdrawn
    Screening --> Withdrawn
    Mobilisation --> Withdrawn
    Placed --> [*]
    Rejected --> [*]
    Withdrawn --> [*]
```

Two kinds of rule per transition, both enforced in
[`JobApplication.Transition`](./src/Domain/JobApplications/JobApplication.cs):

1. **Legality** — is the move allowed from the current state? Always enforced.
2. **Placement eligibility** — right-to-work verified and required tickets valid
   at `StartDate`. Checked against a **small event-fed snapshot** (fed by
   `CandidateUpdated` off the bus), **never** a synchronous read into the
   Candidate service — consistent with Part 1's "events for derived stores" rule.

## Endpoints

One create, one transition, three reads. No `DELETE` — applications are
withdrawn/rejected, never deleted (the history is the record).

| Verb + route | Purpose |
|---|---|
| `POST /v1/applications` | **Submit.** Dedup on `(candidate, job)` → `409`. → `201` + `Location` |
| `POST /v1/applications/{id}/transitions` | **Advance / off-ramp.** `If-Match` required. Body `{ to, reason? }` |
| `GET /v1/applications/{id}` | One application + history + placement link |
| `GET /v1/applications` | Recruiter **worklist** — filter by recruiter/job/candidate/status, paginated |
| `GET /v1/applications/{id}/placement` | The placement, once placed |

Implemented in [`ApplicationsController`](./src/Api/Controllers/ApplicationsController.cs).

## Contracts

The client supplies only what it owns. Submit carries no `recruiterRef` (assigned
server-side from the job's owner), no `status`, no `id`:

```jsonc
// POST /v1/applications
{ "candidateRef": "cand-anna", "jobRef": "job-100" }

// 201 Created   (ETag: "1")
{
  "id": "…", "candidateRef": "cand-anna", "jobRef": "job-100",
  "recruiterRef": "rec-erin", "status": "Submitted",
  "version": 1, "allowedTransitions": ["Screening", "Rejected", "Withdrawn"]
}

// POST /v1/applications/{id}/transitions    If-Match: "1"
{ "to": "Screening", "reason": null }   // reason required for Rejected/Withdrawn
```

**Optimistic concurrency** is via **ETag + `If-Match`**, backed by the aggregate's
`Version` (an EF concurrency token mapping to a SQL `rowversion`). `GET` returns
the `ETag`; a transition must send `If-Match`. Stale tag → `412`, so two
recruiters can't double-advance and emit duplicate events. **Refs stay opaque
strings**; the worklist's `candidateName`/`jobTitle` come from the same event-fed
read model — no N extra lookups.

## Auth

**Authentication — three callers, all `Bearer` JWT validated against Entra**
(see [`Program.cs`](./src/Api/Program.cs)):

- Recruiters / staff → **Entra ID** (workforce).
- Candidates → **Entra External ID**, **direct token pass-through**: the API
  enforces `candidateRef == token.sub` itself (ownership stays in the owning
  service, no BFF trust).
- Services (inbound integrations) → app registration / **managed identity**.

**Authorization — per transition, not per route.** Because all status changes go
through one endpoint, the policy inspects `to` + role + ownership
([`TransitionAuthorization`](./src/Application/Abstractions/Actor.cs)):

| Action | Who |
|---|---|
| Submit | Candidate (own) or Recruiter |
| → Screening / Mobilisation / Placed / Rejected | Recruiter |
| → Withdrawn | Candidate (own) or Recruiter |
| Read | Candidate sees only their own (else `404`, not `403`, to avoid leaking existence) |

## Validation & errors

Two layers, by *where a check belongs*:

- **Edge / structural** (→ `400`): shape only — FluentValidation in the slice
  validators (e.g. reason required for Rejected/Withdrawn).
- **Domain guards** (→ `409/412/422`): legality, eligibility, dedup, concurrency —
  in the domain; the API only translates the refusal.

One contract: **RFC 9457 `ProblemDetails`** everywhere, wired once in
[`ProblemExceptionHandler`](./src/Api/Infrastructure/ProblemExceptionHandler.cs);
the `type` URI names the exact rule.

| Code | When |
|---|---|
| `400` | Structural validation (with `errors` map) |
| `401` / `403` | Unauthenticated / forbidden |
| `404` | Not found (also instead of `403` on reads) |
| `409` | **Collision** — `(candidate, job)` already exists |
| `412` | Stale `ETag` (concurrency) |
| `422` | **Domain-rule violation** — illegal transition or eligibility not met |

`422` for rules, `409` only for collisions — the client can tell a *duplicate*
from a *forbidden action* without parsing text.

## Versioning

**URL path versioning** (`/v1/...`) via `Asp.Versioning`. Additive changes stay in
`v1`; breaking changes (removed/renamed field, type change, optional→required,
changed status-code meaning) go to `v2`. New enum values are softened because
clients read `allowedTransitions` instead of hard-coding the machine. `v1`/`v2`
run in parallel for a deprecation window; `v1` carries a `Sunset` header.

## Project structure

Clean dependency-free **Domain** core + vertical-slice use-cases. An architecture
test ([`DependencyTests`](./tests/Architecture.Tests/DependencyTests.cs)) asserts
`Domain` references nothing — so the state machine can't rot.

```
src/
├─ Domain/          # aggregate, state machine, guards, events — zero deps
├─ Application/     # vertical slices: Submit · Transition · GetApplication · GetWorklist
├─ Infrastructure/  # EF Core repo, read model, Service Bus publisher, event consumer
└─ Api/             # controllers, ProblemDetails, auth, ETag, versioning, OTel, health
```

A write flows one way, and the read model that feeds eligibility/display is fed by
events — never a sync read into another service:

```mermaid
flowchart LR
    client["Recruiter / Candidate"] -->|"POST transition (If-Match)"| api["Api · controller"]
    api --> slice["Application · handler"]
    slice --> domain["Domain · JobApplication.Transition"]
    domain --> repo["Infrastructure · EF repo (Azure SQL)"]
    slice -->|"domain events"| bus(["Service Bus"])
    bus --> consumer["Consumer (BackgroundService)"]
    consumer --> rm[("Eligibility / display read model")]
    rm -.eligibility snapshot.-> slice
```

## Running it in production on Azure

**Compute — Azure Container Apps, not Functions.** This is a recruiter-facing
synchronous API with a domain state machine, and the assignment grades
auth/validation/error-handling/versioning — all first-class in ASP.NET Core. ACA
scales on **both** HTTP load and **Service Bus depth** (KEDA), so one app hosts
both faces — the HTTP API and the `CandidateUpdated` consumer — without operating
K8s.

**Deployment — blue/green.** Image → ACR (tagged by git SHA), pulled via managed
identity. Each deploy is a new health-probed ACA revision deployed at **0%
traffic**, smoke-tested, then flipped to 100%. Rollback = shift traffic back. EF
migrations run as a **discrete pipeline step**, never at app startup.

**Monitoring — OpenTelemetry → Azure Monitor.** Structured logs to Log Analytics
(each line carries the `ProblemDetails` `traceId`); distributed traces propagate
`traceparent` through bus messages into payroll's trace; domain metrics off the
events (submissions, transitions, placements, eligibility rejections). Alerts on
error rate, p95, failed health, and **dead-letter queue depth** (stale-snapshot
early warning). `/health/live` + `/health/ready` drive the ACA probes.

**Terraform — stack-per-environment.** Reusable modules + per-env state; prod is a
separate state file. Provisions only what this service owns; the shared Service
Bus namespace and Entra are referenced via `data` sources. Secrets stay out of
state. See [infra/README.md](./infra/README.md).

**CI/CD — Azure DevOps** (Azure Repos + Azure Pipelines; GitHub is only this
exercise's submission vehicle). App and infra pipelines are separate.

```mermaid
flowchart LR
    pr["PR"] --> ci["CI: build · unit+integration+arch tests · SAST · SCA · image→ACR"]
    ci --> dev["Deploy dev (auto)"]
    dev --> stg["Deploy staging"]
    stg --> gate{{"manual approval"}}
    gate --> prod["Deploy prod (blue/green)"]
```

Build once, promote the same image SHA dev → staging → prod, prod behind a manual
approval gate. Auth to Azure is **OIDC / workload-identity federation** — no
stored secrets. See [`azure-pipelines/`](./azure-pipelines).

**Quality — a lean gate.** Unit tests exhaustively cover the state machine;
integration tests (WebApplicationFactory + SQLite) cover dedup/409, ETag/412,
illegal/422, and ProblemDetails shapes; an architecture test guards the
dependency rule. Static gates (analyzers, nullable, SAST, SCA, coverage) block in
CI. Event-schema assertions in the integration tests keep a breaking event change
from silently reaching payroll.

## The prototype

See the [root README](./README.md) for how to run it and exercise the full flow.
It runs locally without Azure: SQLite instead of Azure SQL, an in-memory bus
stand-in instead of Service Bus, and a dev auth scheme so you can set roles with
headers. Everything else — the state machine, guards, contracts, ETag concurrency,
ProblemDetails, the event-fed read model — is the real implementation.
