using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Dtos;
using ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.GetWarehouseTaskHistory;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;

/// <summary>Both the write side (called by WarehouseTaskHistoryEventHandler) and read side
/// (GetWarehouseTaskHistoryQuery) of Task History - one table, two Application-layer port interfaces.</summary>
public sealed class WarehouseTaskHistoryStore(WarehouseManagementDbContext dbContext) : IWarehouseTaskHistoryWriter, IWarehouseTaskHistoryReadStore
{
    public async Task RecordAsync(Guid warehouseTaskId, string eventType, string description, DateTimeOffset occurredAt, CancellationToken cancellationToken = default)
    {
        dbContext.WarehouseTaskHistoryEntries.Add(new WarehouseTaskHistoryEntry(warehouseTaskId, eventType, description, occurredAt));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<WarehouseTaskHistoryEntryDto>> GetHistoryAsync(Guid warehouseTaskId, CancellationToken cancellationToken = default)
    {
        // Ordered in-memory, not server-side: SQLite (this platform's integration-test provider) cannot
        // translate ORDER BY over DateTimeOffset - the same reason LotHistoryReadStore's own CreatedAt
        // ordering is applied after ToListAsync rather than as part of the IQueryable.
        var entries = await dbContext.WarehouseTaskHistoryEntries
            .Where(h => h.WarehouseTaskId == warehouseTaskId)
            .ToListAsync(cancellationToken);

        return entries
            .OrderBy(h => h.OccurredAt)
            .Select(h => new WarehouseTaskHistoryEntryDto(h.Id, h.EventType, h.Description, h.OccurredAt))
            .ToList();
    }
}
