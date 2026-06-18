using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using WorkPac.Applications.Domain.Common;
using WorkPac.Applications.Domain.JobApplications;
using WorkPac.Applications.Infrastructure.Messaging;

namespace WorkPac.Applications.Integration.Tests;

/// <summary>
/// Spins up the real API over a throwaway SQLite file, in Development (so the Dev
/// auth scheme is available) with the dev seeder off. Read-model rows are seeded
/// synchronously via the projector for deterministic tests.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"workpac-itest-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        // UseSetting is read early enough to win under the minimal hosting model
        // (ConfigureAppConfiguration runs too late, after Program reads config at build time).
        builder.UseSetting("ConnectionStrings:Applications", $"Data Source={_dbPath}");
        builder.UseSetting("SeedDevData", "false");
    }

    public async Task SeedJobAsync(string jobRef, string recruiterRef, string[] requiredTickets, DateOnly start)
    {
        using var scope = Services.CreateScope();
        var projector = scope.ServiceProvider.GetRequiredService<ReadModelProjector>();
        await projector.ApplyAsync(
            new JobUpdated(jobRef, $"Job {jobRef}", recruiterRef, requiredTickets,
                new Money(45.50m, "AUD"), new Money(65m, "AUD"), start),
            CancellationToken.None);
    }

    public async Task SeedCandidateAsync(string candidateRef, bool rightToWork, params Ticket[] tickets)
    {
        using var scope = Services.CreateScope();
        var projector = scope.ServiceProvider.GetRequiredService<ReadModelProjector>();
        await projector.ApplyAsync(
            new CandidateUpdated(candidateRef, $"Name {candidateRef}", rightToWork, tickets),
            CancellationToken.None);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && File.Exists(_dbPath)) File.Delete(_dbPath);
    }
}
