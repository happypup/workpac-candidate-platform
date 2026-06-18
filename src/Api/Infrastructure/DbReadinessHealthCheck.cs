using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using WorkPac.Applications.Infrastructure.Persistence;

namespace WorkPac.Applications.Api.Infrastructure;

/// <summary>Readiness probe — the service is ready only if it can reach its store.</summary>
public sealed class DbReadinessHealthCheck(ApplicationsDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken ct = default)
    {
        return await db.Database.CanConnectAsync(ct)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Cannot reach the applications database.");
    }
}
