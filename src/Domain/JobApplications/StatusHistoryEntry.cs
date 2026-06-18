namespace WorkPac.Applications.Domain.JobApplications;

/// <summary>
/// One row in the transition log. The collection of these IS the status history —
/// posting a transition appends one entry. <c>From</c> is null for the initial
/// Submitted entry.
/// </summary>
/// <remarks>
/// A class, not a record: as a keyed owned entity, EF tracks it by reference
/// identity. Record value-equality would make a new entry look like an edit of an
/// existing one, breaking change tracking.
/// </remarks>
public sealed class StatusHistoryEntry
{
    // Surrogate key owned by the persistence layer (EF-generated). The domain
    // doesn't set it: a pre-set key makes EF infer the row already exists and
    // issue an UPDATE instead of an INSERT for an appended entry.
    public Guid Id { get; private set; }
    public ApplicationStatus? From { get; private set; }
    public ApplicationStatus To { get; private set; }
    public string ChangedBy { get; private set; } = null!;
    public DateTimeOffset ChangedAt { get; private set; }
    public string? Reason { get; private set; }

    private StatusHistoryEntry() { }

    public StatusHistoryEntry(
        ApplicationStatus? from, ApplicationStatus to,
        string changedBy, DateTimeOffset changedAt, string? reason)
    {
        From = from;
        To = to;
        ChangedBy = changedBy;
        ChangedAt = changedAt;
        Reason = reason;
    }
}
