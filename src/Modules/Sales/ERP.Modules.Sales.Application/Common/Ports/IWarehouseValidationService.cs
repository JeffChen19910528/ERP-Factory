namespace ERP.Modules.Sales.Application.Common.Ports;

/// <summary>Validates a Warehouse reference against the Warehouse module's public REST API - same
/// rationale as ICustomerValidationService. Backs CreateSalesOrder.md's "Warehouse must belong to
/// Company" / "Validate Warehouse" rules.</summary>
public interface IWarehouseValidationService
{
    Task<WarehouseValidationResult> GetAsync(Guid warehouseId, CancellationToken cancellationToken = default);
}

public sealed record WarehouseValidationResult(bool Exists, bool IsActive);
