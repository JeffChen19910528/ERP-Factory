namespace ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Queries.GetWarehouseTaskHistory;

/// <summary>Write side of Task History, implemented in Infrastructure against the same DbContext -
/// separated from IWarehouseTaskHistoryReadStore only because one is written by event handlers and the
/// other read by a query, not because they represent different storage.</summary>
public interface IWarehouseTaskHistoryWriter
{
    Task RecordAsync(Guid warehouseTaskId, string eventType, string description, DateTimeOffset occurredAt, CancellationToken cancellationToken = default);
}
