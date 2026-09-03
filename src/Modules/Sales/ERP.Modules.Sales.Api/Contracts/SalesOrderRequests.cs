using ERP.Modules.Sales.Application.SalesOrders.Dtos;

namespace ERP.Modules.Sales.Api.Contracts;

/// <summary>Code is not here - it is generated automatically (ISalesOrderNumberService), per
/// docs/specifications/usecases/sales/CreateSalesOrder.md: "Order Number generated automatically".</summary>
public sealed record CreateSalesOrderRequest(
    Guid CustomerId, Guid WarehouseId, Guid CurrencyId, Guid? PriceListId, decimal ExchangeRate, DateOnly OrderDate,
    DateOnly DeliveryDate, Guid? SalespersonId, Guid? DepartmentId, Guid? ProjectId, decimal DocumentDiscountPercentage,
    string? Remark, IReadOnlyCollection<SalesOrderLineInput> Lines);

public sealed record AddSalesOrderLineRequest(SalesOrderLineInput Line);
