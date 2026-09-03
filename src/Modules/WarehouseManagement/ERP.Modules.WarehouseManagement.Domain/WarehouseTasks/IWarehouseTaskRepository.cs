namespace ERP.Modules.WarehouseManagement.Domain.WarehouseTasks;

public interface IWarehouseTaskRepository
{
    Task<WarehouseTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(WarehouseTask task);

    void Update(WarehouseTask task);
}
