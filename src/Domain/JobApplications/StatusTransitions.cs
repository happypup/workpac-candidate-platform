namespace WorkPac.Applications.Domain.JobApplications;

/// <summary>
/// The funnel state machine in one place. Defines which target states are legal
/// from each current state; <see cref="JobApplication"/> is the only caller.
/// Keeping this here (not spread across endpoints) is the whole reason the API
/// exposes one transitions sub-resource rather than a method per step.
/// </summary>
public static class StatusTransitions
{
    private static readonly IReadOnlyDictionary<ApplicationStatus, ApplicationStatus[]> Map =
        new Dictionary<ApplicationStatus, ApplicationStatus[]>
        {
            [ApplicationStatus.Submitted]    = [ApplicationStatus.Screening, ApplicationStatus.Rejected, ApplicationStatus.Withdrawn],
            [ApplicationStatus.Screening]    = [ApplicationStatus.Mobilisation, ApplicationStatus.Rejected, ApplicationStatus.Withdrawn],
            [ApplicationStatus.Mobilisation] = [ApplicationStatus.Placed, ApplicationStatus.Rejected, ApplicationStatus.Withdrawn],
            [ApplicationStatus.Placed]       = [],
            [ApplicationStatus.Rejected]     = [],
            [ApplicationStatus.Withdrawn]    = [],
        };

    /// <summary>The legal next states from <paramref name="from"/> (drives <c>allowedTransitions</c>).</summary>
    public static IReadOnlyCollection<ApplicationStatus> From(ApplicationStatus from) => Map[from];

    public static bool IsLegal(ApplicationStatus from, ApplicationStatus to) => Map[from].Contains(to);
}
