namespace ERP.Modules.WarehouseManagement.Domain.CrossDock;

public interface ICrossDockTaskRepository
{
    Task<CrossDockTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CrossDockTask?> GetByWarehouseTaskIdAsync(Guid warehouseTaskId, CancellationToken cancellationToken = default);

    void Add(CrossDockTask task);

    void Update(CrossDockTask task);
}
