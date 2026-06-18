using WorkPac.Applications.Domain.Common;
using WorkPac.Applications.Domain.JobApplications;

namespace WorkPac.Applications.Application.Abstractions;

/// <summary>
/// Event-fed snapshot of a candidate, maintained from <c>CandidateUpdated</c>
/// events off the bus. The service reads this — never the Candidate service
/// synchronously.
/// </summary>
public sealed record CandidateSnapshot(
    string CandidateRef,
    string Name,
    bool RightToWorkVerified,
    IReadOnlyList<Ticket> Tickets);

/// <summary>Event-fed snapshot of a job (from <c>JobUpdated</c> events).</summary>
public sealed record JobSnapshot(
    string JobRef,
    string Title,
    string OwningRecruiterRef,
    IReadOnlyList<string> RequiredTickets,
    Money PayRate,
    Money ChargeRate,
    DateOnly StartDate);

/// <summary>The local read model the write path consults for refs, eligibility, and display.</summary>
public interface IReadModel
{
    Task<CandidateSnapshot?> GetCandidateAsync(string candidateRef, CancellationToken ct);
    Task<JobSnapshot?> GetJobAsync(string jobRef, CancellationToken ct);
}
