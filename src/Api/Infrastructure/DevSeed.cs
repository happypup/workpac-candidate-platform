using Microsoft.Extensions.DependencyInjection;
using WorkPac.Applications.Domain.Common;
using WorkPac.Applications.Domain.JobApplications;
using WorkPac.Applications.Infrastructure.Messaging;

namespace WorkPac.Applications.Api.Infrastructure;

/// <summary>
/// Development-only sample data, pushed through the in-memory bus so it exercises
/// the real consumer → projector → read-model path. anna is eligible to be placed;
/// ben is not (no right to work, missing the HR licence) — handy for demoing 422.
/// </summary>
public static class DevSeed
{
    public static async Task PublishAsync(IServiceProvider services)
    {
        var source = services.GetRequiredService<InMemoryIntegrationEventSource>();

        await source.PublishAsync(new JobUpdated(
            "job-100", "Civil Plant Operator", "rec-erin",
            ["WhiteCard", "HRLicence"],
            new Money(45.50m, "AUD"), new Money(65.00m, "AUD"),
            new DateOnly(2026, 8, 1)));

        await source.PublishAsync(new CandidateUpdated(
            "cand-anna", "Anna Nguyen", true,
            [new Ticket("WhiteCard", new DateOnly(2027, 1, 1)), new Ticket("HRLicence", new DateOnly(2027, 1, 1))]));

        await source.PublishAsync(new CandidateUpdated(
            "cand-ben", "Ben Smith", false,
            [new Ticket("WhiteCard", new DateOnly(2027, 1, 1))]));
    }
}
