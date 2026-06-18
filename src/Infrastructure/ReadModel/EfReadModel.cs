using Microsoft.EntityFrameworkCore;
using WorkPac.Applications.Application.Abstractions;
using WorkPac.Applications.Domain.Common;
using WorkPac.Applications.Domain.JobApplications;
using WorkPac.Applications.Infrastructure.Persistence;

namespace WorkPac.Applications.Infrastructure.ReadModel;

public sealed class EfReadModel(ApplicationsDbContext db) : IReadModel
{
    public async Task<CandidateSnapshot?> GetCandidateAsync(string candidateRef, CancellationToken ct)
    {
        var c = await db.Candidates.FirstOrDefaultAsync(x => x.CandidateRef == candidateRef, ct);
        return c is null
            ? null
            : new CandidateSnapshot(
                c.CandidateRef, c.Name, c.RightToWorkVerified,
                c.Tickets.Select(t => new Ticket(t.Code, t.ExpiresOn)).ToList());
    }

    public async Task<JobSnapshot?> GetJobAsync(string jobRef, CancellationToken ct)
    {
        var j = await db.Jobs.FirstOrDefaultAsync(x => x.JobRef == jobRef, ct);
        return j is null
            ? null
            : new JobSnapshot(
                j.JobRef, j.Title, j.OwningRecruiterRef, j.RequiredTickets,
                new Money(j.PayAmount, j.PayCurrency),
                new Money(j.ChargeAmount, j.ChargeCurrency),
                j.StartDate);
    }
}
