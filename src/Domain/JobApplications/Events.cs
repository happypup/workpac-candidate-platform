using WorkPac.Applications.Domain.Common;

namespace WorkPac.Applications.Domain.JobApplications;

/// <summary>Raised on every status change (including null → Submitted).</summary>
public sealed record ApplicationStatusChanged(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid ApplicationId,
    ApplicationStatus? From,
    ApplicationStatus To,
    string ChangedBy) : IDomainEvent;

/// <summary>Raised when an application reaches Placed — the event payroll consumes.</summary>
public sealed record PlacementCreated(
    Guid EventId,
    DateTimeOffset OccurredAt,
    Guid ApplicationId,
    Guid PlacementId,
    string CandidateRef,
    string JobRef,
    Money PayRate,
    Money ChargeRate,
    DateOnly StartDate) : IDomainEvent;
