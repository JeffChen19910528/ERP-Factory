using ERP.Modules.Sales.Application.SalesReturns.Dtos;
using SalesReturnEntity = global::ERP.Modules.Sales.Domain.SalesReturns.SalesReturn;

namespace ERP.Modules.Sales.Application.SalesReturns.Mapping;

public static class SalesReturnMapping
{
    public static SalesReturnDto ToDto(this SalesReturnEntity salesReturn) => new(
        salesReturn.Id,
        salesReturn.Code,
        salesReturn.SalesOrderId,
        salesReturn.CustomerId,
        salesReturn.WarehouseId,
        salesReturn.ReturnDate,
        salesReturn.Reason,
        salesReturn.Status.ToString(),
        salesReturn.WorkflowInstanceId,
        salesReturn.TotalAmount,
        salesReturn.Lines.Select(l => new SalesReturnLineDto(l.Id, l.SalesOrderLineId, l.ProductId, l.Quantity, l.UnitPrice, l.Reason, l.LineTotal)).ToArray());
}
