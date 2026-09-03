namespace ERP.BuildingBlocks.Messaging;

/// <summary>
/// Publishes <see cref="IIntegrationEvent"/> instances onto the message bus. Application-layer code in any
/// module may depend on this abstraction without taking a hard dependency on MassTransit/RabbitMQ.
/// </summary>
public interface IIntegrationEventPublisher
{
    Task PublishAsync<TEvent>(TEvent integrationEvent, CancellationToken cancellationToken = default)
        where TEvent : class, IIntegrationEvent;
}
