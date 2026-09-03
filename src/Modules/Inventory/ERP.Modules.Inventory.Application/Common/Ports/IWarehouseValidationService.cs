namespace ERP.Modules.Inventory.Application.Common.Ports;

/// <summary>See IProductValidationService for the rationale.</summary>
public interface IWarehouseValidationService
{
    Task<WarehouseValidationResult> GetAsync(Guid warehouseId, CancellationToken cancellationToken = default);
}

public sealed record WarehouseValidationResult(bool Exists, bool IsActive);
