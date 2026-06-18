using Microsoft.EntityFrameworkCore;
using WorkPac.Applications.Application.Abstractions;
using WorkPac.Applications.Domain.JobApplications;

namespace WorkPac.Applications.Infrastructure.Persistence;

public sealed class EfApplicationRepository(ApplicationsDbContext db) : IApplicationRepository
{
    // Owned navigations (History, Placement) are eager-loaded by EF automatically.
    public async Task<JobApplication?> GetAsync(Guid id, CancellationToken ct) =>
        await db.Applications.FirstOrDefaultAsync(a => a.Id == id, ct);

    public Task<bool> ExistsAsync(string candidateRef, string jobRef, CancellationToken ct) =>
        db.Applications.AnyAsync(a => a.CandidateRef == candidateRef && a.JobRef == jobRef, ct);

    public void Add(JobApplication application) => db.Applications.Add(application);

    public async Task SaveChangesAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A concurrent writer moved the Version on (the Version token didn't match).
            throw new ConcurrencyException("The application was modified by another request. Re-read and retry.");
        }
    }
}
