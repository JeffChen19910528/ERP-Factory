using ERP.Modules.Sales.Application.SalesReturns.Dtos;

namespace ERP.Modules.Sales.Api.Contracts;

public sealed record CreateSalesReturnRequest(
    string Code, Guid SalesOrderId, Guid WarehouseId, DateOnly ReturnDate, string? Reason, IReadOnlyCollection<SalesReturnLineInput> Lines);
