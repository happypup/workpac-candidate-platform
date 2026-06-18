# WorkPac — Candidate Platform (take-home)

Design and a working prototype for a system to manage job applications and match
candidates to jobs.

## Where things are

| Document | What |
|---|---|
| [WORKFLOW.md](./WORKFLOW.md) | The business, before any design |
| [ARCHITECTURE.md](./ARCHITECTURE.md) | **Part 1** — whole-system design: data model, service split, integrations, matching, scaling, diagrams |
| [API.md](./API.md) | **Part 2** — the job-applications C# API, in depth, + how it runs on Azure |
| [analysis.md](./analysis.md) | Plain-English breakdown of the assignment |

| Code | What |
|---|---|
| [`src/`](./src) | The Applications service — a working ASP.NET Core (.NET 9) Web API |
| [`tests/`](./tests) | Unit (state machine), integration (API + SQLite), architecture tests |
| [`infra/`](./infra) | Terraform — modules + stack-per-environment |
| [`azure-pipelines/`](./azure-pipelines) | Azure DevOps app + infra pipelines |

## Run the prototype

Needs the .NET 9 SDK. It runs **locally without Azure**: SQLite stands in for Azure
SQL, an in-memory bus stand-in for Service Bus, and a dev-only auth scheme lets you
set the caller with headers. The state machine, guards, contracts, ETag
concurrency, ProblemDetails, and the event-fed read model are all the real
implementation.

```bash
cd src
dotnet run --project Api
# listening on http://localhost:5016 ; OpenAPI at /openapi/v1.json
```

On startup it seeds (via the real event consumer) one job and two candidates:
`cand-anna` (eligible) and `cand-ben` (no right to work → fails the placement guard).

### Exercise the full flow

Auth in dev is two headers: `X-Debug-User` (the subject) and `X-Debug-Role`
(`Candidate` | `Recruiter`).

```bash
B=http://localhost:5016/v1/applications
REC='-H X-Debug-User:rec-erin -H X-Debug-Role:Recruiter'
ANNA='-H X-Debug-User:cand-anna -H X-Debug-Role:Candidate'

# Submit (201, ETag: "1"). recruiterRef is assigned server-side from the job.
curl -s $ANNA -H Content-Type:application/json -X POST $B \
  -d '{"candidateRef":"cand-anna","jobRef":"job-100"}'

# Advance through the funnel (If-Match carries the current ETag each step).
ID=...   # the id from above
curl -s $REC -H Content-Type:application/json -H 'If-Match:"1"' -X POST $B/$ID/transitions -d '{"to":"Screening"}'
curl -s $REC -H Content-Type:application/json -H 'If-Match:"2"' -X POST $B/$ID/transitions -d '{"to":"Mobilisation"}'
curl -s $REC -H Content-Type:application/json -H 'If-Match:"3"' -X POST $B/$ID/transitions -d '{"to":"Placed"}'
curl -s $REC $B/$ID/placement      # snapshotted pay/charge rates
```

Things to try: a duplicate submit (`409`), submitting as someone else (`403`), an
illegal `Submitted → Placed` (`422 illegal_transition`), a stale `If-Match`
(`412`), placing `cand-ben` (`422 eligibility_not_met`), and the worklist
(`GET /v1/applications`).

## Tests

```bash
cd src && dotnet test WorkPac.Applications.sln
# Domain 16 · Architecture 1 · Integration 8
```

## AI tools used

Built with **Claude Code** (Anthropic) — used for the architecture discussion,
generating the C# prototype, Terraform, and pipelines, and as a pair-programmer
for debugging (e.g. the EF Core owned-entity tracking issue behind the concurrency
token).

## A note on GitHub

This repository is the **submission vehicle** for the exercise. The production
design targets an all-Azure stack — **Azure Repos + Azure Pipelines** — as
described in [API.md](./API.md); GitHub is not part of that architecture.
