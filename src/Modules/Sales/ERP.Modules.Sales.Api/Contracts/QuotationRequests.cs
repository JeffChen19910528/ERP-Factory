using ERP.Modules.Sales.Application.Quotations.Dtos;

namespace ERP.Modules.Sales.Api.Contracts;

public sealed record CreateQuotationRequest(
    string Code, Guid CustomerId, Guid WarehouseId, Guid CurrencyId, decimal ExchangeRate, DateOnly QuotationDate,
    DateOnly ExpiryDate, Guid? SalespersonId, Guid? DepartmentId, string? Remark, IReadOnlyCollection<QuotationLineInput> Lines);

public sealed record ConvertQuotationRequest(DateOnly DeliveryDate);
