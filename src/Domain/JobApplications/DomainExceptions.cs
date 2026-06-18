namespace WorkPac.Applications.Domain.JobApplications;

/// <summary>
/// Base for domain-rule violations. <see cref="Code"/> becomes the
/// <c>ProblemDetails.type</c> suffix so clients can branch on the exact rule.
/// These map to HTTP 422 at the edge — well-formed requests the rules forbid.
/// </summary>
public abstract class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

/// <summary>An attempt to move to a state that isn't legal from the current one.</summary>
public sealed class IllegalTransitionException(ApplicationStatus from, ApplicationStatus to)
    : DomainException("illegal_transition", $"Cannot transition from {from} to {to}.");

/// <summary>An attempt to place a candidate who fails the eligibility guard.</summary>
public sealed class EligibilityNotMetException(string detail)
    : DomainException("eligibility_not_met", detail);
