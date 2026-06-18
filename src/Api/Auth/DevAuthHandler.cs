using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace WorkPac.Applications.Api.Auth;

/// <summary>
/// Local-only auth scheme so the API is exercisable with curl without a real Entra
/// token. Reads <c>X-Debug-User</c> (the subject) and <c>X-Debug-Role</c>
/// (Candidate|Recruiter). Registered only in Development; production uses JWT bearer.
/// </summary>
public sealed class DevAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Dev";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var user = Request.Headers["X-Debug-User"].FirstOrDefault();
        var role = Request.Headers["X-Debug-Role"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(role))
            return Task.FromResult(AuthenticateResult.NoResult());

        var claims = new[]
        {
            new Claim("sub", user),
            new Claim(ClaimTypes.NameIdentifier, user),
            new Claim("role", role),
            new Claim(ClaimTypes.Role, role)
        };
        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }
}
