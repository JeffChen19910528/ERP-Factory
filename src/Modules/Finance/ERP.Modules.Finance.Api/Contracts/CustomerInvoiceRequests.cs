using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateCustomerInvoiceRequest(
    string InvoiceNumber, Guid CustomerId, Guid? InvoiceRequestId, Guid ReceivableAccountId, Guid FiscalPeriodId, DateOnly InvoiceDate,
    DateOnly DueDate, string Description, IReadOnlyList<CustomerInvoiceLineRequest> Lines);

public sealed record RecordCustomerInvoiceCollectionRequest(decimal Amount, Guid CashAccountId, DateOnly CollectionDate);
