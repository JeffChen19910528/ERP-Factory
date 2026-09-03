using ERP.Modules.WarehouseManagement.Application.CrossDock.Dtos;
using ERP.Modules.WarehouseManagement.Application.CrossDock.Queries.GetCrossDockTaskHistory;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;

/// <summary>Both the write side (called by CrossDockHistoryEventHandler) and read side
/// (GetCrossDockTaskHistoryQuery) of Cross Dock History - one table, two Application-layer port interfaces -
/// mirrors WaveHistoryStore exactly.</summary>
public sealed class CrossDockHistoryStore(WarehouseManagementDbContext dbContext) : ICrossDockHistoryWriter, ICrossDockHistoryReadStore
{
    public async Task RecordAsync(Guid crossDockTaskId, string eventType, string detail, DateTimeOffset occurredAt, Guid? actorId, CancellationToken cancellationToken = default)
    {
        dbContext.CrossDockHistoryEntries.Add(new CrossDockHistoryEntry(crossDockTaskId, eventType, detail, occurredAt, actorId));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<CrossDockHistoryEntryDto>> GetHistoryAsync(Guid crossDockTaskId, CancellationToken cancellationToken = default)
    {
        // Ordered in-memory, not server-side: SQLite (this platform's integration-test provider) cannot
        // translate ORDER BY over DateTimeOffset - the same reason WaveHistoryStore's own ordering is
        // applied after ToListAsync rather than as part of the IQueryable.
        var entries = await dbContext.CrossDockHistoryEntries
            .Where(h => h.CrossDockTaskId == crossDockTaskId)
            .ToListAsync(cancellationToken);

        return entries
            .OrderBy(h => h.OccurredAt)
            .Select(h => new CrossDockHistoryEntryDto(h.Id, h.EventType, h.Detail, h.OccurredAt, h.ActorId))
            .ToList();
    }
}
