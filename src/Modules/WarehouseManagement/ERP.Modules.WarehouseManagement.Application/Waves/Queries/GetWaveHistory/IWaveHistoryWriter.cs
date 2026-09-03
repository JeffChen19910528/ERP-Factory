namespace ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveHistory;

/// <summary>Write side of Wave History, implemented in Infrastructure against the same DbContext - mirrors
/// IWarehouseTaskHistoryWriter exactly (Business Rule 9, docs/specifications/usecases/warehouse/
/// WavePicking.md).</summary>
public interface IWaveHistoryWriter
{
    Task RecordAsync(Guid waveId, string eventType, string detail, DateTimeOffset occurredAt, Guid? actorId, CancellationToken cancellationToken = default);
}
