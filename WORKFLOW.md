# Business Workflow

What the business does, before we design the system.

WorkPac is a labour-hire agency. Candidates apply for work; clients raise jobs;
WorkPac matches and places people, then employs them (employer-of-record).

## The workflow

```
Candidates apply            Clients raise jobs
  (specific job or            ("Request Staff")
   general pool)                    |
        |                           |
        +-------------+-------------+
                      v
                  MATCHING            score(candidate, job)
                      v
                THE FUNNEL
              Recruitment            review, checks, licences, right-to-work
                  -> Mobilisation    client approves, inductions
                  -> Placed          ~6,000/mo placed
```

## Key decisions

- **Candidate always applies.** Matching only *suggests*; the candidate
  confirms. One write path.

## Numbers that matter

- ~30,000 applications/month -> ~170/hour. Tiny write load.
- ~1.5M candidate pool -> matching is the real scaling problem (search, not
  writes).
</content>
