using Microsoft.EntityFrameworkCore;
using WorkPac.Applications.Application.Abstractions;
using WorkPac.Applications.Application.Contracts;
using WorkPac.Applications.Infrastructure.Persistence;

namespace WorkPac.Applications.Infrastructure.ReadModel;

/// <summary>
/// The worklist read: filter applications and join the read model's display fields
/// (candidate name, job title) in one query — no N extra lookups for the UI.
/// </summary>
public sealed class EfWorklistQuery(ApplicationsDbContext db) : IWorklistQuery
{
    public async Task<PagedResult<WorklistItemDto>> QueryAsync(WorklistFilter filter, CancellationToken ct)
    {
        var apps = db.Applications.AsNoTracking().AsQueryable();
        if (filter.RecruiterRef is not null) apps = apps.Where(a => a.RecruiterRef == filter.RecruiterRef);
        if (filter.JobRef is not null) apps = apps.Where(a => a.JobRef == filter.JobRef);
        if (filter.CandidateRef is not null) apps = apps.Where(a => a.CandidateRef == filter.CandidateRef);
        if (filter.Status is not null) apps = apps.Where(a => a.Status == filter.Status);

        var total = await apps.CountAsync(ct);
        var page = Math.Max(1, filter.Page);
        var size = Math.Clamp(filter.PageSize, 1, 200);

        // Filter + join in SQL; order/page in memory. SQLite can't ORDER BY DateTimeOffset —
        // on Azure SQL (production) this would page server-side. Recruiter desks are small.
        var rows = await (
            from a in apps
            join c in db.Candidates on a.CandidateRef equals c.CandidateRef into cj
            from c in cj.DefaultIfEmpty()
            join j in db.Jobs on a.JobRef equals j.JobRef into jj
            from j in jj.DefaultIfEmpty()
            select new
            {
                a.Id,
                a.CandidateRef,
                CandidateName = c != null ? c.Name : null,
                a.JobRef,
                JobTitle = j != null ? j.Title : null,
                a.RecruiterRef,
                a.Status,
                a.UpdatedAt
            }).ToListAsync(ct);

        var items = rows
            .OrderByDescending(r => r.UpdatedAt)
            .Skip((page - 1) * size).Take(size)
            .Select(r => new WorklistItemDto(
                r.Id, r.CandidateRef, r.CandidateName ?? r.CandidateRef,
                r.JobRef, r.JobTitle ?? r.JobRef, r.RecruiterRef,
                r.Status.ToString(), r.UpdatedAt))
            .ToList();

        return new PagedResult<WorklistItemDto>(items, page, size, total);
    }
}
