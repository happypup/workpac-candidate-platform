namespace WorkPac.Applications.Domain.Common;

/// <summary>
/// A domain event raised by the aggregate. Carries a stable <see cref="EventId"/>
/// so downstream consumers (payroll, notifications, matching) stay idempotent.
/// </summary>
public interface IDomainEvent
{
    Guid EventId { get; }
    DateTimeOffset OccurredAt { get; }
}
