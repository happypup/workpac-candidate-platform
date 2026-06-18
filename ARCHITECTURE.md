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
- **Placement** — `Id`, `ApplicationId`, `CandidateRef`, `JobRef`, `StartDate`,
  `Status` (Active / Ended) — created when an application reaches Placed; the
  seam handed to payroll

### Recruiter Container

**Recruiter**
- `Id`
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

    apps["<b>Applications Service ★</b><br/>JobApplication · StatusHistory · Placement"]

    matching["<b>Matching Service</b><br/>search index (owns no data)"]

    candidate ~~~ jobs ~~~ apps ~~~ matching
```

### Platform pieces (named, not built here)

Identity & Access (Entra ID / B2C — and where the thin `Recruiter` reference
lives, so it is not its own service), Notifications, Blob storage for documents,
and an event bus.

### Boundary calls worth flagging

- **Fold Client → Jobs, fold Recruiter → Identity.** Both are thin entities that
  earn nothing from a dedicated service. Resisting one-service-per-entity is the
  point.
- **Sync for queries, events for downstream.** Matching reads job/candidate data
  synchronously; status-change and "Placement created" events flow over the bus
  to payroll, notifications, and to reindex matching — so the index stays fresh
  without coupling the write path to it.

