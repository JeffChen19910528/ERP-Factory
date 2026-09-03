namespace ERP.BuildingBlocks.Messaging;

/// <summary>
/// Marker contract for an event published on the cross-process message bus (RabbitMQ, via MassTransit).
/// This is deliberately distinct from the in-process MediatR <c>INotification</c> contracts every module
/// already uses for cross-module choreography (e.g. <c>ApprovalOutcomeAnnounced</c>,
/// <c>InventoryReservationRequested</c>) - those stay in-process. <see cref="IIntegrationEvent"/> is new,
/// additive infrastructure for future out-of-process integration and is not yet consumed by any module.
/// </summary>
public interface IIntegrationEvent
{
    /// <summary>Unique identifier for this specific event occurrence, for idempotency/dedup on the consumer side.</summary>
    Guid EventId { get; }

    /// <summary>UTC timestamp the event was raised.</summary>
    DateTime OccurredAtUtc { get; }
}
