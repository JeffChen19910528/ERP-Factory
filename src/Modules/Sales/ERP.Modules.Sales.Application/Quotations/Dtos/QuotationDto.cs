namespace ERP.Modules.Sales.Application.Quotations.Dtos;

public sealed record QuotationLineInput(Guid ProductId, decimal Quantity, decimal UnitPrice, decimal DiscountPercentage, Guid? TaxProfileId, string? Remark);

public sealed record QuotationLineDto(Guid Id, Guid ProductId, decimal Quantity, decimal UnitPrice, decimal DiscountPercentage, Guid? TaxProfileId, string? Remark, decimal LineTotal);

public sealed record QuotationDto(
    Guid Id,
    string Code,
    Guid CustomerId,
    Guid WarehouseId,
    Guid CurrencyId,
    decimal ExchangeRate,
    DateOnly QuotationDate,
    DateOnly ExpiryDate,
    Guid? SalespersonId,
    Guid? DepartmentId,
    string? Remark,
    string Status,
    Guid? ConvertedSalesOrderId,
    Guid? WorkflowInstanceId,
    decimal TotalAmount,
    IReadOnlyCollection<QuotationLineDto> Lines);
