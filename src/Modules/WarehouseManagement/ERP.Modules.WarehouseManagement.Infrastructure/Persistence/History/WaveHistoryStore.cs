using ERP.Modules.WarehouseManagement.Application.Waves.Dtos;
using ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveHistory;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;

/// <summary>Both the write side (called by WaveHistoryEventHandler) and read side (GetWaveHistoryQuery) of
/// Wave History - one table, two Application-layer port interfaces - mirrors WarehouseTaskHistoryStore
/// exactly.</summary>
public sealed class WaveHistoryStore(WarehouseManagementDbContext dbContext) : IWaveHistoryWriter, IWaveHistoryReadStore
{
    public async Task RecordAsync(Guid waveId, string eventType, string detail, DateTimeOffset occurredAt, Guid? actorId, CancellationToken cancellationToken = default)
    {
        dbContext.WaveHistoryEntries.Add(new WaveHistoryEntry(waveId, eventType, detail, occurredAt, actorId));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<WaveHistoryEntryDto>> GetHistoryAsync(Guid waveId, CancellationToken cancellationToken = default)
    {
        // Ordered in-memory, not server-side: SQLite (this platform's integration-test provider) cannot
        // translate ORDER BY over DateTimeOffset - the same reason WarehouseTaskHistoryStore's own ordering
        // is applied after ToListAsync rather than as part of the IQueryable.
        var entries = await dbContext.WaveHistoryEntries
            .Where(h => h.WaveId == waveId)
            .ToListAsync(cancellationToken);

        return entries
            .OrderBy(h => h.OccurredAt)
            .Select(h => new WaveHistoryEntryDto(h.Id, h.EventType, h.Detail, h.OccurredAt, h.ActorId))
            .ToList();
    }
}
