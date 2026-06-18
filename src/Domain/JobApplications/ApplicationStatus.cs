namespace WorkPac.Applications.Domain.JobApplications;

/// <summary>
/// The funnel. Submitted → Screening → Mobilisation → Placed, with two terminal
/// off-ramps (Rejected, Withdrawn). The legal moves between these live in
/// <see cref="StatusTransitions"/> — this enum is just the set of states.
/// </summary>
public enum ApplicationStatus
{
    Submitted,
    Screening,
    Mobilisation,
    Placed,
    Rejected,
    Withdrawn
}
