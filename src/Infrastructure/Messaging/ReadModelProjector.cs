using Microsoft.EntityFrameworkCore;
using WorkPac.Applications.Infrastructure.Persistence;

namespace WorkPac.Applications.Infrastructure.Messaging;

/// <summary>
/// Applies inbound integration events to the local read model (upsert). This is the
/// consumer's core logic, kept separate from the hosting so it's directly testable.
/// Idempotent: re-applying the same update converges to the same row.
/// </summary>
public sealed class ReadModelProjector(ApplicationsDbContext db)
{
    public async Task ApplyAsync(CandidateUpdated e, CancellationToken ct)
    {
        var candidate = await db.Candidates.FirstOrDefaultAsync(c => c.CandidateRef == e.CandidateRef, ct);
        if (candidate is null)
        {
            candidate = new CandidateReadEntity { CandidateRef = e.CandidateRef };
            db.Candidates.Add(candidate);
        }

        candidate.Name = e.Name;
        candidate.RightToWorkVerified = e.RightToWorkVerified;
        candidate.Tickets = e.Tickets
            .Select(t => new TicketEntity { Code = t.Code, ExpiresOn = t.ExpiresOn })
            .ToList();

        await db.SaveChangesAsync(ct);
    }

    public async Task ApplyAsync(JobUpdated e, CancellationToken ct)
    {
        var job = await db.Jobs.FirstOrDefaultAsync(j => j.JobRef == e.JobRef, ct);
        if (job is null)
        {
            job = new JobReadEntity { JobRef = e.JobRef };
            db.Jobs.Add(job);
        }

        job.Title = e.Title;
        job.OwningRecruiterRef = e.OwningRecruiterRef;
        job.RequiredTickets = [.. e.RequiredTickets];
        job.PayAmount = e.PayRate.Amount;
        job.PayCurrency = e.PayRate.Currency;
        job.ChargeAmount = e.ChargeRate.Amount;
        job.ChargeCurrency = e.ChargeRate.Currency;
        job.StartDate = e.StartDate;

        await db.SaveChangesAsync(ct);
    }
}
