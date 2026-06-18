using Microsoft.Extensions.Logging;
using WorkPac.Applications.Application.Abstractions;
using WorkPac.Applications.Domain.Common;

namespace WorkPac.Applications.Infrastructure.Messaging;

/// <summary>
/// Prototype outbound publisher — logs each event. In production this is an Azure
/// Service Bus sender (topics + subscriptions), ideally fed by a transactional
/// outbox so publish and commit can't diverge.
/// </summary>
public sealed class InMemoryEventPublisher(ILogger<InMemoryEventPublisher> logger) : IEventPublisher
{
    public Task PublishAsync(IEnumerable<IDomainEvent> events, CancellationToken ct)
    {
        foreach (var e in events)
            logger.LogInformation(
                "Published domain event {EventType} {EventId} at {OccurredAt:o}",
                e.GetType().Name, e.EventId, e.OccurredAt);

        return Task.CompletedTask;
    }
}
