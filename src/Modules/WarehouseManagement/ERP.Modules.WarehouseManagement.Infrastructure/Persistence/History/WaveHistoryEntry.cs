namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;

/// <summary>
/// Infrastructure-level persisted read-row, one per domain event a Wave has ever raised - mirrors
/// WarehouseTaskHistoryEntry exactly (Business Rule 9, docs/specifications/usecases/warehouse/
/// WavePicking.md). Not a Domain concept/aggregate of its own; pure traceability, written eagerly by
/// WaveHistoryEventHandler as each event is published.
/// </summary>
public sealed class WaveHistoryEntry
{
    public Guid Id { get; private set; }

    public Guid WaveId { get; private set; }

    public string EventType { get; private set; } = null!;

    public string Detail { get; private set; } = null!;

    public DateTimeOffset OccurredAt { get; private set; }

    public Guid? ActorId { get; private set; }

    private WaveHistoryEntry()
    {
    }

    public WaveHistoryEntry(Guid waveId, string eventType, string detail, DateTimeOffset occurredAt, Guid? actorId)
    {
        Id = Guid.NewGuid();
        WaveId = waveId;
        EventType = eventType;
        Detail = detail;
        OccurredAt = occurredAt;
        ActorId = actorId;
    }
}
