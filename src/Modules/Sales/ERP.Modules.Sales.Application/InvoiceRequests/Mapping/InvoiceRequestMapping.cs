using ERP.Modules.Sales.Application.InvoiceRequests.Dtos;
using InvoiceRequestEntity = global::ERP.Modules.Sales.Domain.InvoiceRequests.InvoiceRequest;

namespace ERP.Modules.Sales.Application.InvoiceRequests.Mapping;

public static class InvoiceRequestMapping
{
    public static InvoiceRequestDto ToDto(this InvoiceRequestEntity invoiceRequest) => new(
        invoiceRequest.Id,
        invoiceRequest.Code,
        invoiceRequest.SalesOrderId,
        invoiceRequest.ShipmentId,
        invoiceRequest.CustomerId,
        invoiceRequest.CurrencyId,
        invoiceRequest.Status.ToString(),
        invoiceRequest.WorkflowInstanceId,
        invoiceRequest.RequestedAmount,
        invoiceRequest.Lines.Select(l => new InvoiceRequestLineDto(l.Id, l.SalesOrderLineId, l.ProductId, l.Quantity, l.UnitPrice, l.LineAmount)).ToArray());
}
