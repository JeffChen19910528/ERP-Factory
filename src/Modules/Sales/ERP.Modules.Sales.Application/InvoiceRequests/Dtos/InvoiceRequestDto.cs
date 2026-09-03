namespace ERP.Modules.Sales.Application.InvoiceRequests.Dtos;

public sealed record InvoiceRequestLineInput(Guid SalesOrderLineId, Guid ProductId, decimal Quantity, decimal UnitPrice);

public sealed record InvoiceRequestLineDto(Guid Id, Guid SalesOrderLineId, Guid ProductId, decimal Quantity, decimal UnitPrice, decimal LineAmount);

public sealed record InvoiceRequestDto(
    Guid Id,
    string Code,
    Guid SalesOrderId,
    Guid ShipmentId,
    Guid CustomerId,
    Guid CurrencyId,
    string Status,
    Guid? WorkflowInstanceId,
    decimal RequestedAmount,
    IReadOnlyCollection<InvoiceRequestLineDto> Lines);
