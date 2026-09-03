namespace ERP.Modules.WarehouseManagement.Domain.PutAway;

public interface IPutAwayTaskRepository
{
    Task<PutAwayTask?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<PutAwayTask?> GetByWarehouseTaskIdAsync(Guid warehouseTaskId, CancellationToken cancellationToken = default);

    void Add(PutAwayTask task);

    void Update(PutAwayTask task);
}
