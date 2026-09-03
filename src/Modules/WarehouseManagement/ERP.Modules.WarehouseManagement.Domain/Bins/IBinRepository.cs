namespace ERP.Modules.WarehouseManagement.Domain.Bins;

public interface IBinRepository
{
    Task<Bin?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsWithCodeInWarehouseAsync(Guid warehouseId, string code, Guid? excludeBinId = null, CancellationToken cancellationToken = default);

    /// <summary>Added for Put-away's Bin confirmation (docs/specifications/usecases/warehouse/PutAway.md) -
    /// resolves the Bin a scan's or manual-entry's Code refers to, scoped to one Warehouse.</summary>
    Task<Bin?> GetByCodeAsync(Guid warehouseId, string code, CancellationToken cancellationToken = default);

    void Add(Bin bin);

    void Update(Bin bin);

    void Remove(Bin bin);
}
