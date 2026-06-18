using WorkPac.Applications.Domain.Common;

namespace WorkPac.Applications.Application.Abstractions;

/// <summary>
/// Publishes domain events to the bus (Azure Service Bus in production). Consumers
/// are idempotent on <see cref="IDomainEvent.EventId"/>. In production a
/// transactional outbox would sit between the commit and the publish; the
/// prototype publishes after commit.
/// </summary>
public interface IEventPublisher
{
    Task PublishAsync(IEnumerable<IDomainEvent> events, CancellationToken ct);
}
