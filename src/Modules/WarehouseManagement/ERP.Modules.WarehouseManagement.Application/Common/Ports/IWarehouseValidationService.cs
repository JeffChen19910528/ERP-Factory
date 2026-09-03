namespace ERP.Modules.WarehouseManagement.Application.Common.Ports;

/// <summary>Module-local copy of the same port every other module (Purchase/Sales/Inventory) already
/// maintains independently - no shared library reference, per module-boundary-standard.md.</summary>
public interface IWarehouseValidationService
{
    Task<WarehouseValidationResult> GetAsync(Guid warehouseId, CancellationToken cancellationToken = default);
}

public sealed record WarehouseValidationResult(bool Exists, bool IsActive);
