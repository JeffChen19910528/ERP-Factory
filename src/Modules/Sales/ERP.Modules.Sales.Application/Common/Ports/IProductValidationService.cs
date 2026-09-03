namespace ERP.Modules.Sales.Application.Common.Ports;

/// <summary>
/// See ICustomerValidationService for the rationale. Backs the CreateSalesOrder.md business rules
/// "Product must be Active" and "Product must be Saleable".
/// </summary>
public interface IProductValidationService
{
    Task<ProductValidationResult> GetAsync(Guid productId, CancellationToken cancellationToken = default);
}

public sealed record ProductValidationResult(bool Exists, bool IsActive, bool IsSaleable);
