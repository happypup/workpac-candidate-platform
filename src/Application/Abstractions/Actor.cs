using WorkPac.Applications.Domain.JobApplications;

namespace WorkPac.Applications.Application.Abstractions;

public enum ActorRole { Candidate, Recruiter }

/// <summary>The authenticated caller, projected from the bearer token (sub + role).</summary>
public sealed record Actor(string UserId, ActorRole Role);

/// <summary>
/// Per-transition authorization — the consequence of the single transitions
/// endpoint: who may act is decided by the target state plus ownership, not by the
/// route. Pure and unit-testable; the API enforces authentication, this enforces
/// the rule.
/// </summary>
public static class TransitionAuthorization
{
    public static bool IsAllowed(ApplicationStatus to, ActorRole role, bool isOwner) => to switch
    {
        // Candidates may withdraw their own application; recruiters may too.
        ApplicationStatus.Withdrawn =>
            role == ActorRole.Recruiter || (role == ActorRole.Candidate && isOwner),

        // The funnel moves and rejection are recruiter-only.
        ApplicationStatus.Screening
            or ApplicationStatus.Mobilisation
            or ApplicationStatus.Placed
            or ApplicationStatus.Rejected => role == ActorRole.Recruiter,

        _ => false
    };
}
