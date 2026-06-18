using WorkPac.Applications.Domain.Common;

namespace WorkPac.Applications.Domain.JobApplications;

/// <summary>A licence/certification the candidate holds, with its expiry.</summary>
public sealed record Ticket(string Code, DateOnly ExpiresOn);

/// <summary>
/// The verdict the placement guard checks. Computed from the event-fed snapshot of
/// candidate + job data (never a synchronous read into the Candidate service).
/// </summary>
public sealed record EligibilitySnapshot(bool RightToWorkVerified, bool RequiredTicketsValidAtStart)
{
    public bool IsEligible => RightToWorkVerified && RequiredTicketsValidAtStart;
}

/// <summary>
/// Pure eligibility rules (Part 1's hard filters, applied at placement): right to
/// work must be verified, and every required ticket must be held and not expired
/// before the job's start date.
/// </summary>
public static class EligibilityPolicy
{
    public static EligibilitySnapshot Evaluate(
        bool rightToWorkVerified,
        IReadOnlyCollection<Ticket> candidateTickets,
        IReadOnlyCollection<string> requiredTickets,
        DateOnly startDate)
    {
        var ticketsValid = requiredTickets.All(required =>
            candidateTickets.Any(t => t.Code == required && t.ExpiresOn >= startDate));

        return new EligibilitySnapshot(rightToWorkVerified, ticketsValid);
    }
}

/// <summary>
/// Everything the Placed transition needs that the application itself doesn't own:
/// the eligibility verdict and the Job's rates/start date to snapshot.
/// </summary>
public sealed record PlacementContext(
    EligibilitySnapshot Eligibility,
    Money PayRate,
    Money ChargeRate,
    DateOnly StartDate);
