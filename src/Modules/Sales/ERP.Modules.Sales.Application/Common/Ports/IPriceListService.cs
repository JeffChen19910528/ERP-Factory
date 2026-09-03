namespace ERP.Modules.Sales.Application.Common.Ports;

/// <summary>
/// Resolves a Product's price from a Price List via the PriceList module's public
/// `GET /api/v1/master/price-lists/{id}/price` API (built in Phase 2). Backs
/// docs/metadata/document-types/sales-order.metadata.md's "Price List Required: Yes" /
/// "Customer Price: Supported" rules - used by SalesPricingService when a line's UnitPrice is not
/// supplied explicitly (a manual price override).
/// </summary>
public interface IPriceListService
{
    Task<decimal?> GetPriceAsync(Guid priceListId, Guid productId, decimal quantity, CancellationToken cancellationToken = default);
}
