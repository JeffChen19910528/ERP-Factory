namespace ERP.Modules.WarehouseManagement.Application.CrossDock.Queries.GetCrossDockTaskHistory;

/// <summary>Write side of Cross Dock History, implemented in Infrastructure against the same DbContext -
/// mirrors IWaveHistoryWriter exactly (Business Rule 10, docs/specifications/usecases/warehouse/
/// CrossDock.md).</summary>
public interface ICrossDockHistoryWriter
{
    Task RecordAsync(Guid crossDockTaskId, string eventType, string detail, DateTimeOffset occurredAt, Guid? actorId, CancellationToken cancellationToken = default);
}
