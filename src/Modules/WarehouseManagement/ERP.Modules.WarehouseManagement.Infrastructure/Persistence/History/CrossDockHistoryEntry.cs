namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;

/// <summary>
/// Infrastructure-level persisted read-row, one per domain event a CrossDockTask has ever raised - mirrors
/// WaveHistoryEntry exactly (Business Rule 10, docs/specifications/usecases/warehouse/CrossDock.md). Not a
/// Domain concept/aggregate of its own; pure traceability, written eagerly by CrossDockHistoryEventHandler as
/// each event is published.
/// </summary>
public sealed class CrossDockHistoryEntry
{
    public Guid Id { get; private set; }

    public Guid CrossDockTaskId { get; private set; }

    public string EventType { get; private set; } = null!;

    public string Detail { get; private set; } = null!;

    public DateTimeOffset OccurredAt { get; private set; }

    public Guid? ActorId { get; private set; }

    private CrossDockHistoryEntry()
    {
    }

    public CrossDockHistoryEntry(Guid crossDockTaskId, string eventType, string detail, DateTimeOffset occurredAt, Guid? actorId)
    {
        Id = Guid.NewGuid();
        CrossDockTaskId = crossDockTaskId;
        EventType = eventType;
        Detail = detail;
        OccurredAt = occurredAt;
        ActorId = actorId;
    }
}
