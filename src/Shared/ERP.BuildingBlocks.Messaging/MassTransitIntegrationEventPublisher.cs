using MassTransit;

namespace ERP.BuildingBlocks.Messaging;

/// <summary>
/// Default <see cref="IIntegrationEventPublisher"/> implementation, backed by MassTransit's
/// <see cref="IPublishEndpoint"/> (topic/fanout publish - one event type, many potential consumers).
/// </summary>
public sealed class MassTransitIntegrationEventPublisher(IPublishEndpoint publishEndpoint) : IIntegrationEventPublisher
{
    public Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : class, IIntegrationEvent
        => publishEndpoint.Publish(integrationEvent, cancellationToken);
}
