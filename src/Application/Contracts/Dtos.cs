using WorkPac.Applications.Domain.JobApplications;

namespace WorkPac.Applications.Application.Contracts;

public sealed record MoneyDto(decimal Amount, string Currency);

/// <summary>Summary view of an application — also the body returned by submit/transition.</summary>
public sealed record ApplicationDto(
    Guid Id,
    string CandidateRef,
    string JobRef,
    string RecruiterRef,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int Version,
    IReadOnlyList<string> AllowedTransitions);

public sealed record StatusHistoryDto(
    string? From,
    string To,
    string ChangedBy,
    DateTimeOffset ChangedAt,
    string? Reason);

public sealed record PlacementDto(
    Guid Id,
    Guid ApplicationId,
    string CandidateRef,
    string JobRef,
    MoneyDto PayRate,
    MoneyDto ChargeRate,
    DateOnly StartDate,
    string Status);

/// <summary>Full application detail: summary + transition log + placement (if any).</summary>
public sealed record ApplicationDetailDto(
    Guid Id,
    string CandidateRef,
    string JobRef,
    string RecruiterRef,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    int Version,
    IReadOnlyList<string> AllowedTransitions,
    IReadOnlyList<StatusHistoryDto> StatusHistory,
    PlacementDto? Placement);

/// <summary>One row of the recruiter worklist. Display fields are joined from the read model.</summary>
public sealed record WorklistItemDto(
    Guid Id,
    string CandidateRef,
    string CandidateName,
    string JobRef,
    string JobTitle,
    string RecruiterRef,
    string Status,
    DateTimeOffset UpdatedAt);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

/// <summary>Maps the aggregate to its DTOs in one place.</summary>
public static class ApplicationMapper
{
    private static IReadOnlyList<string> Allowed(JobApplication a) =>
        a.AllowedTransitions.Select(s => s.ToString()).ToList();

    public static ApplicationDto ToDto(JobApplication a) => new(
        a.Id, a.CandidateRef, a.JobRef, a.RecruiterRef, a.Status.ToString(),
        a.CreatedAt, a.UpdatedAt, a.Version, Allowed(a));

    public static ApplicationDetailDto ToDetail(JobApplication a) => new(
        a.Id, a.CandidateRef, a.JobRef, a.RecruiterRef, a.Status.ToString(),
        a.CreatedAt, a.UpdatedAt, a.Version, Allowed(a),
        a.History.Select(h => new StatusHistoryDto(
            h.From?.ToString(), h.To.ToString(), h.ChangedBy, h.ChangedAt, h.Reason)).ToList(),
        a.Placement is null ? null : new PlacementDto(
            a.Placement.Id, a.Placement.ApplicationId, a.Placement.CandidateRef, a.Placement.JobRef,
            new MoneyDto(a.Placement.PayRate.Amount, a.Placement.PayRate.Currency),
            new MoneyDto(a.Placement.ChargeRate.Amount, a.Placement.ChargeRate.Currency),
            a.Placement.StartDate, a.Placement.Status.ToString()));
}
