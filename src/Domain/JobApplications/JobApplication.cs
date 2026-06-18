using WorkPac.Applications.Domain.Common;
using PlacementEntity = WorkPac.Applications.Domain.JobApplications.Placement;

namespace WorkPac.Applications.Domain.JobApplications;

/// <summary>
/// The aggregate root and the whole point of this service: the lifecycle of one
/// job application, as a state machine — not CRUD with a status column. All status
/// changes go through <see cref="Transition"/>, which is the single place the
/// funnel rules and the placement guard are enforced.
/// </summary>
public sealed class JobApplication
{
    private readonly List<StatusHistoryEntry> _history = [];
    private readonly List<IDomainEvent> _events = [];

    public Guid Id { get; private set; }
    public string CandidateRef { get; private set; } = null!;
    public string JobRef { get; private set; } = null!;
    public string RecruiterRef { get; private set; } = null!;
    public ApplicationStatus Status { get; private set; }

    /// <summary>Optimistic-concurrency token. Surfaced to clients as the ETag; an
    /// <c>If-Match</c> that doesn't equal this is rejected with 412.</summary>
    public int Version { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public Placement? Placement { get; private set; }

    public IReadOnlyList<StatusHistoryEntry> History => _history;
    public IReadOnlyList<IDomainEvent> DomainEvents => _events;

    /// <summary>The legal next states from the current one — clients read this
    /// instead of hard-coding the state machine.</summary>
    public IReadOnlyCollection<ApplicationStatus> AllowedTransitions => StatusTransitions.From(Status);

    private JobApplication() { }

    /// <summary>
    /// Submit — the single write path that creates an application. Always starts in
    /// Submitted; the recruiter is the job's owning recruiter (assigned server-side).
    /// Dedup on (candidate, job) is enforced one layer out, before this is called.
    /// </summary>
    public static JobApplication Submit(
        Guid id, string candidateRef, string jobRef, string recruiterRef,
        string submittedBy, DateTimeOffset now)
    {
        var app = new JobApplication
        {
            Id = id,
            CandidateRef = candidateRef,
            JobRef = jobRef,
            RecruiterRef = recruiterRef,
            Status = ApplicationStatus.Submitted,
            Version = 1,
            CreatedAt = now,
            UpdatedAt = now
        };

        app._history.Add(new StatusHistoryEntry(
            null, ApplicationStatus.Submitted, submittedBy, now, null));
        app._events.Add(new ApplicationStatusChanged(
            Guid.NewGuid(), now, id, null, ApplicationStatus.Submitted, submittedBy));

        return app;
    }

    /// <summary>
    /// Advance or off-ramp. Enforces transition legality always; for the move to
    /// Placed it also enforces the eligibility guard and snapshots the Placement.
    /// Appends a history entry and raises the matching domain event(s).
    /// </summary>
    public void Transition(
        ApplicationStatus to, string changedBy, string? reason,
        PlacementContext? placement, DateTimeOffset now)
    {
        if (!StatusTransitions.IsLegal(Status, to))
            throw new IllegalTransitionException(Status, to);

        if (to == ApplicationStatus.Placed)
        {
            ArgumentNullException.ThrowIfNull(placement);
            if (!placement.Eligibility.IsEligible)
                throw new EligibilityNotMetException(
                    $"Candidate is not eligible to be placed (rightToWork={placement.Eligibility.RightToWorkVerified}, " +
                    $"requiredTicketsValid={placement.Eligibility.RequiredTicketsValidAtStart}).");

            Placement = PlacementEntity.Create(
                Id, CandidateRef, JobRef, placement.PayRate, placement.ChargeRate, placement.StartDate);
            _events.Add(new PlacementCreated(
                Guid.NewGuid(), now, Id, Placement.Id, CandidateRef, JobRef,
                placement.PayRate, placement.ChargeRate, placement.StartDate));
        }

        var from = Status;
        Status = to;
        UpdatedAt = now;
        Version++;
        _history.Add(new StatusHistoryEntry(from, to, changedBy, now, reason));
        _events.Add(new ApplicationStatusChanged(Guid.NewGuid(), now, Id, from, to, changedBy));
    }

    public void ClearDomainEvents() => _events.Clear();

    /// <summary>Reconstruct from persistence — no rules re-applied, no events raised.</summary>
    public static JobApplication Rehydrate(
        Guid id, string candidateRef, string jobRef, string recruiterRef,
        ApplicationStatus status, int version,
        DateTimeOffset createdAt, DateTimeOffset updatedAt,
        IEnumerable<StatusHistoryEntry> history, Placement? placement)
    {
        var app = new JobApplication
        {
            Id = id,
            CandidateRef = candidateRef,
            JobRef = jobRef,
            RecruiterRef = recruiterRef,
            Status = status,
            Version = version,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt,
            Placement = placement
        };
        app._history.AddRange(history);
        return app;
    }
}
