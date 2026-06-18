using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace WorkPac.Applications.Infrastructure.Messaging;

/// <summary>
/// The hosted consumer — the second face of the service. Reads inbound integration
/// events and projects them into the read model. In production this is the
/// Service Bus subscription processor; here it drains the in-memory source. It
/// runs in the same app as the HTTP API (ACA scales each face independently).
/// </summary>
public sealed class IntegrationEventConsumer(
    IIntegrationEventSource source,
    IServiceScopeFactory scopeFactory,
    ILogger<IntegrationEventConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var integrationEvent in source.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var projector = scope.ServiceProvider.GetRequiredService<ReadModelProjector>();

                switch (integrationEvent)
                {
                    case CandidateUpdated c:
                        await projector.ApplyAsync(c, stoppingToken);
                        break;
                    case JobUpdated j:
                        await projector.ApplyAsync(j, stoppingToken);
                        break;
                    default:
                        logger.LogWarning("Ignoring unknown integration event {Type}", integrationEvent.GetType().Name);
                        break;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Production: retry with backoff, then dead-letter for replay. Never silent loss.
                logger.LogError(ex, "Failed to project integration event {Type}", integrationEvent.GetType().Name);
            }
        }
    }
}
