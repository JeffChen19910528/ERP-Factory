namespace ERP.Modules.Purchase.Application.Common.Ports;

/// <summary>Same rationale/pattern as Sales' own IWarehouseValidationService - a separate local copy per the established no-shared-library convention (module-boundary-standard.md).</summary>
public interface IWarehouseValidationService
{
    Task<WarehouseValidationResult> GetAsync(Guid warehouseId, CancellationToken cancellationToken = default);
}

public sealed record WarehouseValidationResult(bool Exists, bool IsActive);
