namespace ERP.Modules.WarehouseManagement.Application.Common.Ports;

/// <summary>Module-local copy of the same port every other module (Purchase/Sales/Inventory) already
/// maintains independently - no shared library reference, per module-boundary-standard.md.</summary>
public interface IProductValidationService
{
    Task<ProductValidationResult> GetAsync(Guid productId, CancellationToken cancellationToken = default);
}

public sealed record ProductValidationResult(bool Exists, bool IsActive);
