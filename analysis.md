# WorkPac assignment — plain-English breakdown

The assignment is two paragraphs of prose. The "questions" are the things to
cover, pulled out below as a list. Two groups: Part 1 is the wide system view
(everything, including matching); Part 2 zooms into just the job-applications API
and how it runs in production.

## Part 1 — Design the whole system

"A system to manage job applications and match candidates to jobs." Answer:

1. **Architecture** — the big picture of how it's built.
2. **Data model** — the main entities/tables and how they relate.
3. **Service split** — which separate pieces / microservices.
4. **Integrations** — other systems it talks to.
5. **Candidate-to-job matching** — the matching logic.
6. **Scaling** — how it handles growth over time.
7. **Diagram** — include one.

## Part 2 — Design one piece in detail: the C# API for job applications

"Inside that system, design the C# API for managing job applications." Answer:

8. **Endpoints** — the API routes.
9. **Contracts** — request/response shapes.
10. **Auth** — login / permissions.
11. **Validation** — checking inputs.
12. **Error handling**.
13. **Versioning** — v1, v2 of the API.
14. **Project structure** — folders / layers.

Then, how you'd **run it in production on Azure**:

15. **Deployment** — how it ships.
16. **Monitoring** — how you watch it.
17. **Compute platform** — which Azure compute you'd pick and **why**.
18. **Terraform** — infrastructure-as-code.
19. **CI/CD pipeline** — build/test/deploy automation.
20. **Quality** — how you keep quality high before code ships.

## How to hand it in

- Put it in a **GitHub repo** with a README.
- Choose the format: **working prototype** (real C# API + infra + scripts),
  **written answers** (Markdown + diagrams + snippets), or **both**.
- **Say which AI tools you used.**
- **Due Friday 19 June 2026.**

## Relationship between the two parts

Part 2 is nested inside Part 1, not separate. Part 1 is the macro design (all
services, data model, matching, scaling). Part 2 takes just the *job-applications*
service from Part 1's service split and fleshes it out as a concrete,
production-grade C# API. Matching lives in Part 1 only; they chose the simpler
job-applications CRUD service as the thing to make concrete in Part 2.
