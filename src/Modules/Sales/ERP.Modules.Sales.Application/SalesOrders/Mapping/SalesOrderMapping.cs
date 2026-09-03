using ERP.Modules.Sales.Application.SalesOrders.Dtos;
using SalesOrderEntity = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrder;

namespace ERP.Modules.Sales.Application.SalesOrders.Mapping;

public static class SalesOrderMapping
{
    public static SalesOrderDto ToDto(this SalesOrderEntity order) => new(
        order.Id,
        order.Code,
        order.CustomerId,
        order.WarehouseId,
        order.CurrencyId,
        order.PriceListId,
        order.ExchangeRate,
        order.OrderDate,
        order.DeliveryDate,
        order.SalespersonId,
        order.DepartmentId,
        order.ProjectId,
        order.SourceQuotationId,
        order.Remark,
        order.Status.ToString(),
        order.DocumentDiscountPercentage.Value,
        order.LinesSubtotal,
        order.TotalAmount,
        order.Lines.Select(l => new SalesOrderLineDto(l.Id, l.ProductId, l.Quantity, l.UnitPrice, l.DiscountPercentage.Value, l.TaxProfileId, l.TaxAmount, l.LineWarehouseId, l.Remark, l.LineTotal)).ToArray());
}
