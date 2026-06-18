using System.Security.Claims;
using WorkPac.Applications.Application.Abstractions;

namespace WorkPac.Applications.Api.Auth;

/// <summary>Projects the authenticated principal into the domain <see cref="Actor"/>.</summary>
public static class ActorFactory
{
    public static Actor ToActor(this ClaimsPrincipal user)
    {
        var id = user.FindFirst("sub")?.Value
                 ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value
                 ?? throw new InvalidOperationException("Authenticated principal has no subject claim.");

        var roleClaim = user.FindFirst("role")?.Value ?? user.FindFirst(ClaimTypes.Role)?.Value;

        // Least privilege: recruiter only when explicitly asserted, otherwise candidate.
        var role = string.Equals(roleClaim, "Recruiter", StringComparison.OrdinalIgnoreCase)
            ? ActorRole.Recruiter
            : ActorRole.Candidate;

        return new Actor(id, role);
    }
}
