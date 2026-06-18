# Architecture

Part 1 system design for WorkPac's job-application and candidate-matching
platform. Built on [WORKFLOW.md](./WORKFLOW.md).

## Data model

The model drives everything else, so we start here.

Five containers, one primary entity each. Remaining entities live inline in the
container that owns them.

Naming convention: `XxxId` = a reference within the same container (owned, hard
FK). `XxxRef` = a reference to data another container owns (a soft reference).

```mermaid
erDiagram
    CLIENT        ||--o{ JOB             : raises
    CANDIDATE     ||--o{ DOCUMENT        : has
    CANDIDATE     ||--o{ JOBAPPLICATION  : submits
    JOB           ||--o{ JOBAPPLICATION  : receives
    RECRUITER     ||--o{ JOBAPPLICATION  : owns
    JOBAPPLICATION ||--o{ STATUSHISTORY   : logs
    JOBAPPLICATION ||--o| PLACEMENT       : results-in

    CANDIDATE {
        id Id
        string Name
        string[] Skills
        ticket[] Tickets
        string Location
        bool RightToWork
    }
    DOCUMENT {
        id Id
        id CandidateId
        string Type
        string FileUrl
        enum VerifiedStatus
    }
    CLIENT {
        id Id
        string Name
        string Industry
    }
    JOB {
        id Id
        ref ClientRef
        string Title
        string Location
        ticket[] RequiredTickets
        money PayRate
        money ChargeRate
        date StartDate
        enum Status
    }
    JOBAPPLICATION {
        id Id
        ref CandidateRef
        ref JobRef
        ref RecruiterRef
        enum Status
        datetime CreatedAt
    }
    STATUSHISTORY {
        id Id
        id ApplicationId
        enum FromStatus
        enum ToStatus
        datetime ChangedAt
    }
    PLACEMENT {
        id Id
        id ApplicationId
        ref CandidateRef
        ref JobRef
        money PayRate
        money ChargeRate
        date StartDate
        enum Status
    }
    RECRUITER {
        id Id
        string Name
        string Email
    }
```

### Candidate Container

**Candidate**
- `Id`
- `Name`, contact
- `Skills`
- `Tickets` — licences/certifications held (with expiry)
- `Location`
- `Availability`
- `RightToWork` — verified yes/no
- **Document[]** — `Id`, `CandidateId`, `Type` (resume / licence /
  right-to-work evidence), `FileUrl`, `VerifiedStatus`

### Client Container

**Client**
- `Id`
- `Name`
- `Industry` (blue / white collar, health & social care)

A client has many jobs (see Job).

### Job Container

**Job**
- `Id`
- `ClientRef`
- `Title` / role
- `Location`
- `RequiredTickets` — licences/certifications needed
- `PayRate` — agreed rate paid to the candidate
- `ChargeRate` — rate billed to the client (the margin is the business)
- `StartDate`
- `Status` — Open / Filled / Closed

### JobApplication Container

**JobApplication**
- `Id`
- `CandidateRef`
- `JobRef`
- `RecruiterRef`
- `Status` — Submitted → Screening → Mobilisation → Placed
  (+ Rejected / Withdrawn)
- `CreatedAt`, `UpdatedAt`
- **StatusHistory[]** — `Id`, `ApplicationId`, `FromStatus`, `ToStatus`,
  `ChangedBy`, `ChangedAt` — history of status changes
- **Placement** — `Id`, `ApplicationId`, `CandidateRef`, `JobRef`, `PayRate`,
  `ChargeRate`, `StartDate`, `Status` (Active / Ended) — created when an
  application reaches Placed; the seam handed to payroll. The rates are
  **snapshotted** from the Job at placement time, so a later edit to the Job
  never silently changes what someone is paid or what the client is billed.

### General pool — modelled, not a new entity

A candidate can apply to a **specific job** or to the **general pool** ("open to
work"). Only the first creates a `JobApplication` — an application **always**
references a `Job`. The pool is simply the candidate being **available and
indexed**: `Availability` set on the Candidate, onboarding and right-to-work
captured on `Candidate` / `Document`, and the record sitting in the matching
index. Matching then suggests jobs; when the candidate confirms one, a
job-specific `JobApplication` is created — same single write path, no half-formed
applications carrying a null `JobRef`. "Candidate always applies" still holds.

### Recruiter — referenced, not owned

A recruiter is a **system user**, not platform-owned business data. Identity and
profile live in **Entra ID** (see Platform pieces); the platform only holds a
soft `RecruiterRef` (the Entra user id) on `JobApplication`. The fields below are
the **shape we read back from Entra** behind that reference — not a container the
platform stores or runs a service for.

**Recruiter** (projection of the Entra user)
- `Id` — Entra user/object id
- `Name`
- `Email`

## Service split

A container is not a service. We split where there is a distinct reason to
**deploy, scale, or own** independently — not one service per entity. Three
facts from [WORKFLOW.md](./WORKFLOW.md) drive the cut:

- Write load is tiny (~170/hour) → the transactional side does **not** need to
  scale.
- The 1.5M-candidate search is the real scaling axis → matching must be
  separable.
- Candidate always applies → there is **one write path** for applications, which
  wants a single owner.

```mermaid
flowchart TB
    candidate["<b>Candidate Service</b><br/>Candidate · Document"]

    jobs["<b>Jobs Service</b><br/>Client · Job"]

    apps["<b>Applications Service</b><br/>JobApplication · StatusHistory · Placement"]

    matching["<b>Matching Service</b><br/>search index (owns no data)"]

    candidate ~~~ jobs ~~~ apps ~~~ matching
```

The **Applications Service** is the one fleshed out in detail for Part 2 — see
[API.md](./API.md), with a working prototype in [`src/`](./src).

### Platform pieces (named, not built here)

Identity & Access (Entra ID / B2C — and where the thin `Recruiter` reference
lives, so it is not its own service), Notifications, Blob storage for documents,
and an event bus.

### Boundary calls worth flagging

- **Client and Recruiter don't get their own services.** Both are thin entities
  that earn nothing from a dedicated service. Client is owned by the Jobs
  service. Recruiter isn't platform-owned at all — it's an Entra user, sourced
  from Identity & Access and referenced by `RecruiterRef`. No separate service,
  no second source of truth — resisting one-service-per-entity is the point.
- **Sync for the read path, events for derived stores.** A user-facing read
  (a recruiter opening an application) hits the owning service's store directly —
  small and local. Everything *derived* is fed by events instead: Matching does
  **not** read candidate/job data synchronously — it consumes `CandidateUpdated`
  / `JobUpdated` off the bus into its own index and queries that, and
  status-change / "Placement created" events flow the same way to payroll and
  notifications. So derived stores stay fresh (eventually consistent) without
  coupling them — or the write path — to each other.

## Event bus

The backbone for everything downstream. The write path publishes **domain
events**; consumers react at their own pace, so the transactional side never
blocks on them. **Azure Service Bus** (topics + subscriptions).

Core events: `ApplicationStatusChanged`, `PlacementCreated`, `CandidateUpdated`,
`JobUpdated`.

Delivery is **at-least-once**, so every consumer is **idempotent on the event
id**. Failures retry with backoff, then dead-letter for replay — never silent
loss. Matching, payroll, notifications, and integrations are all just
subscribers on this bus; adding one is a new subscription, not a change to the
write path.

## Matching

A **search/ranking service, not a data store** — it owns no data. The index is
built from Candidate and Job data arriving as `CandidateUpdated` / `JobUpdated`
events off the bus, so it runs on **eventual consistency**: a suggestion list
doesn't need to be accurate to the second. It never writes an application —
**matching only suggests; the candidate always applies.** The same index answers
both directions: job → candidates ("find staff") and candidate → jobs ("jobs for
you").

A match runs in two stages:

| Stage | Purpose | Signals |
|---|---|---|
| **1 — Hard filters** | Cut 1.5M to the eligible few (knockouts) | right-to-work; required tickets held **and not expired before `StartDate`**; commutable distance; available by start |
| **2 — Soft scoring** | Rank the survivors, return top N | skills overlap; proximity; availability; reliability / past placements |

Scoring starts as a **transparent weighted sum** so recruiters see the *why*
("all tickets, 12 km away, available Monday"); it can graduate later to a model
trained on which suggestions became placements (the `PlacementCreated` event
closes that loop).

```mermaid
flowchart LR
    bus(["Event bus"]) -- "Candidate/Job updated" --> index[("Azure AI Search index")]
    job["Job or Candidate"] --> filter["1 · Hard filters"]
    index --> filter
    filter --> rank["2 · Soft scoring"]
    rank --> out["Ranked suggestions"]
```

**Why it's its own service / how it scales.** **Azure AI Search** gives the two
stages out of the box — filter clauses, geo-distance, and scoring profiles.
1.5M documents is small for a search engine, so the scaling axis is query volume,
not index size: stateless query nodes replica-scale independently of the tiny
transactional write path.

## Integrations

Other systems the platform exchanges business data with. Distinct from the
platform pieces above: **a platform piece is infra we lean on (Entra, Blob, the
bus); an integration is a system we exchange business data with and do not
own.** The assignment asks which we'd *expect* — for a labour-hire,
employer-of-record agency, these are not optional:

| System | Direction | Data crossing the boundary | Wiring |
|---|---|---|---|
| **Payroll / pay-and-bill** | Out | `Placement` (candidate, job, start date, pay rate, charge rate) | Event |
| **Right-to-work & checks** (VEVO, police, ticket/licence) | Out → callback | Verification request → `RightToWork` / `Document.VerifiedStatus` result | Request + async callback |
| **Job boards** (Seek, Indeed, LinkedIn) | Bidirectional | `Job` posts out; applications in | Out event / in webhook |
| **Client VMS** (Fieldglass, Beeline) | Bidirectional | Jobs in; candidate submissions + status out | Sync API + status events |
| **E-signature** (DocuSign) | Out → callback | Contract/induction at Mobilisation → signed-doc result | Request + async callback |
| **Notifications** (email/SMS — ACS/Twilio) | Out | Candidate/recruiter messages on status change | Event |

```mermaid
flowchart LR
    subgraph platform["WorkPac Platform"]
        apps["Applications Service"]
        jobs["Jobs Service"]
        cand["Candidate Service"]
        bus(["Event bus"])
    end

    apps -- "Placement created" --> payroll["Payroll"]
    apps -- status change --> notif["Notifications"]
    cand -- verify --> checks["Right-to-work / checks"]
    apps -- send / signed --> esign["E-signature"]
    jobs <--> boards["Job boards"]
    jobs <--> vms["Client VMS"]

    apps --> bus
    bus --> payroll
    bus --> notif
```

### Contract sketch

Three wiring patterns cover every row; the column above just says which each uses.

- **Event-out (payroll, notifications).** We publish a domain event
  (`PlacementCreated`, `ApplicationStatusChanged`) to the bus; the integration
  consumes at its own pace. The write path never blocks on the integration being
  up. Events carry a stable event id so consumers are **idempotent** — payroll
  must not double-pay if an event is redelivered. Failures retry with backoff,
  then land in a dead-letter queue for replay, not data loss.
- **Request + async callback (checks, e-signature).** We POST a request and get
  back a correlation id; the result arrives later via webhook. We persist the
  correlation id against the `Document` / `JobApplication` so the callback can be
  matched back. Callbacks are **authenticated** (signature/HMAC) and idempotent
  on the correlation id. A request with no callback inside an SLA window is
  swept and retried.
- **Bidirectional sync (job boards, client VMS).** Outbound is an event the same
  as payroll; inbound is a webhook/poll into an **anti-corruption layer** — one
  adapter per provider that maps their schema to ours, so a Seek or Fieldglass
  field change never leaks past the adapter. Inbound applications are
  deduplicated on (candidate, job) before they hit the Applications Service.

### Boundary call worth flagging

**Integrations attach to the bus, not the write path.** Almost every integration
is a producer or consumer on the event bus we already have — so adding one (a new
job board, a second payroll for a region) is a new subscriber, not a change to
the Applications Service. The two that can't be events — checks and e-signature,
because they answer later — use the correlation-id callback pattern rather than
holding a request open.

## Scaling

The design scales because the axes are **decoupled** — read-heavy search is a
separate service from the write path (see Service split), so each grows on its
own lever instead of forcing a whole-system tier-up. Four axes, and what each
does as load grows over time:

| Axis | Today | As it grows | Lever |
|---|---|---|---|
| **Writes** (applications) | ~170/hr — trivial | More clients/regions, still small | Azure SQL **scales up a tier** (or Hyperscale) long before sharding is ever needed; **read replicas** absorb query fan-out off the primary. The write path is not the bottleneck and isn't expected to become one. |
| **Search** (matching) | 1.5M candidates, small index | More candidates + more recruiter queries | The real axis. **Replicas** for query volume (QPS), **partitions** only if the index outgrows one. Stateless query nodes, so this scales sideways without touching writes. |
| **Bus** (events) | Low event volume | Fan-out widens as integrations are added | Service Bus throughput units; per-subscription concurrency. Slow consumers apply backpressure via their own queue depth — they never slow the producer. Dead-letter absorbs spikes. |
| **Storage** (documents) | Per-candidate files | Linear with candidate growth | Blob scales effectively without limit; cheap, not a concern. |

**The next bottleneck after matching** is read amplification on the
transactional services as matching and integrations query them for fresh
candidate/job data. The lever is already in the design: those reads are served
from the **event-fed read model**, not by hammering the write stores — so growth
in *readers* lands on the index, which we've already established scales on
replicas.

What we deliberately **don't** do: scale the transactional side preemptively. The
numbers say it's tiny; spending complexity there would be optimising the wrong
axis.

