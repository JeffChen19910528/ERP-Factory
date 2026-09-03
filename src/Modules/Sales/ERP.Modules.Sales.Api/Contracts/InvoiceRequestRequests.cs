using ERP.Modules.Sales.Application.InvoiceRequests.Dtos;

namespace ERP.Modules.Sales.Api.Contracts;

public sealed record CreateInvoiceRequestRequest(
    string Code, Guid SalesOrderId, Guid ShipmentId, Guid CurrencyId, IReadOnlyCollection<InvoiceRequestLineInput> Lines);
