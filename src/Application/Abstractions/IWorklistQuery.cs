using WorkPac.Applications.Application.Contracts;
using WorkPac.Applications.Domain.JobApplications;

namespace WorkPac.Applications.Application.Abstractions;

/// <summary>Filters for the recruiter worklist read.</summary>
public sealed record WorklistFilter(
    string? RecruiterRef,
    string? JobRef,
    string? CandidateRef,
    ApplicationStatus? Status,
    int Page,
    int PageSize);

/// <summary>
/// Read-optimised worklist query. Implemented in Infrastructure as a projection
/// that joins applications to the read model's display fields (candidate name, job
/// title) — so the UI needs no N extra lookups.
/// </summary>
public interface IWorklistQuery
{
    Task<PagedResult<WorklistItemDto>> QueryAsync(WorklistFilter filter, CancellationToken ct);
}
