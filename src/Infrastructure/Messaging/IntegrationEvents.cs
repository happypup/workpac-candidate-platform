using System.Threading.Channels;
using WorkPac.Applications.Domain.Common;
using WorkPac.Applications.Domain.JobApplications;

namespace WorkPac.Applications.Infrastructure.Messaging;

/// <summary>Inbound integration events this service consumes off the bus.</summary>
public sealed record CandidateUpdated(
    string CandidateRef, string Name, bool RightToWorkVerified, IReadOnlyList<Ticket> Tickets);

public sealed record JobUpdated(
    string JobRef, string Title, string OwningRecruiterRef,
    IReadOnlyList<string> RequiredTickets, Money PayRate, Money ChargeRate, DateOnly StartDate);

/// <summary>
/// Source of inbound integration events. Production binds this to an Azure Service
/// Bus subscription; the prototype uses an in-memory channel seeded at startup.
/// </summary>
public interface IIntegrationEventSource
{
    IAsyncEnumerable<object> ReadAllAsync(CancellationToken ct);
}

public sealed class InMemoryIntegrationEventSource : IIntegrationEventSource
{
    private readonly Channel<object> _channel = Channel.CreateUnbounded<object>();

    public ValueTask PublishAsync(object integrationEvent, CancellationToken ct = default) =>
        _channel.Writer.WriteAsync(integrationEvent, ct);

    public IAsyncEnumerable<object> ReadAllAsync(CancellationToken ct) =>
        _channel.Reader.ReadAllAsync(ct);
}
