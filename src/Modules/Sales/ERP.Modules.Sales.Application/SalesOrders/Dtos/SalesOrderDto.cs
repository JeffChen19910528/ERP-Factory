namespace ERP.Modules.Sales.Application.SalesOrders.Dtos;

/// <summary>UnitPrice is nullable - omit it to have SalesPricingService resolve it from the order's
/// PriceListId (docs/metadata/document-types/sales-order.metadata.md: "Price List Required: Yes",
/// "Manual Price: Permission Required" - an explicit UnitPrice here is the manual override).</summary>
public sealed record SalesOrderLineInput(Guid ProductId, decimal Quantity, decimal? UnitPrice, decimal DiscountPercentage, Guid? TaxProfileId, Guid? LineWarehouseId, string? Remark);

public sealed record SalesOrderLineDto(Guid Id, Guid ProductId, decimal Quantity, decimal UnitPrice, decimal DiscountPercentage, Guid? TaxProfileId, decimal TaxAmount, Guid? LineWarehouseId, string? Remark, decimal LineTotal);

public sealed record SalesOrderDto(
    Guid Id,
    string Code,
    Guid CustomerId,
    Guid WarehouseId,
    Guid CurrencyId,
    Guid? PriceListId,
    decimal ExchangeRate,
    DateOnly OrderDate,
    DateOnly DeliveryDate,
    Guid? SalespersonId,
    Guid? DepartmentId,
    Guid? ProjectId,
    Guid? SourceQuotationId,
    string? Remark,
    string Status,
    decimal DocumentDiscountPercentage,
    decimal LinesSubtotal,
    decimal TotalAmount,
    IReadOnlyCollection<SalesOrderLineDto> Lines);
