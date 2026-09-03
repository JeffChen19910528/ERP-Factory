namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;

/// <summary>
/// Infrastructure-level persisted read-row, one per domain event a WarehouseTask has ever raised - not a
/// Domain concept/aggregate of its own (WarehouseTask does not enforce any invariant over its own history;
/// it is pure traceability). Written eagerly by WarehouseTaskHistoryEventHandler as each event is
/// published - the only way to answer "Task History" truthfully, since MediatR domain events are otherwise
/// ephemeral (published once, then cleared - see InventoryUnitOfWork's own equivalent for this platform's
/// established dispatch pattern).
/// </summary>
public sealed class WarehouseTaskHistoryEntry
{
    public Guid Id { get; private set; }

    public Guid WarehouseTaskId { get; private set; }

    public string EventType { get; private set; } = null!;

    public string Description { get; private set; } = null!;

    public DateTimeOffset OccurredAt { get; private set; }

    private WarehouseTaskHistoryEntry()
    {
    }

    public WarehouseTaskHistoryEntry(Guid warehouseTaskId, string eventType, string description, DateTimeOffset occurredAt)
    {
        Id = Guid.NewGuid();
        WarehouseTaskId = warehouseTaskId;
        EventType = eventType;
        Description = description;
        OccurredAt = occurredAt;
    }
}
