namespace ERP.Modules.Purchase.Application.Common.Ports;

/// <summary>Same rationale/pattern as this module's own IProductValidationService/IWarehouseValidationService
/// - a separate local copy per the established no-shared-library convention (module-boundary-standard.md).
/// Name is included (unlike Product/Warehouse's own result records) so RFQ's Send notification can address
/// the Supplier by name without a second round-trip.</summary>
public interface ISupplierValidationService
{
    Task<SupplierValidationResult> GetAsync(Guid supplierId, CancellationToken cancellationToken = default);
}

public sealed record SupplierValidationResult(bool Exists, bool IsActive, string? Name);
