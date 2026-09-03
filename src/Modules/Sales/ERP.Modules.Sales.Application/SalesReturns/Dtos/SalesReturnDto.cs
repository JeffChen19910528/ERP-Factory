namespace ERP.Modules.Sales.Application.SalesReturns.Dtos;

public sealed record SalesReturnLineInput(Guid SalesOrderLineId, Guid ProductId, decimal Quantity, decimal UnitPrice, string? Reason);

public sealed record SalesReturnLineDto(Guid Id, Guid SalesOrderLineId, Guid ProductId, decimal Quantity, decimal UnitPrice, string? Reason, decimal LineTotal);

public sealed record SalesReturnDto(
    Guid Id,
    string Code,
    Guid SalesOrderId,
    Guid CustomerId,
    Guid WarehouseId,
    DateOnly ReturnDate,
    string? Reason,
    string Status,
    Guid? WorkflowInstanceId,
    decimal TotalAmount,
    IReadOnlyCollection<SalesReturnLineDto> Lines);
