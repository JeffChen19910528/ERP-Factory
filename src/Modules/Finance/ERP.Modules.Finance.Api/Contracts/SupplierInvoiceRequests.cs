using ERP.Modules.Finance.Application.AccountsPayable.Dtos;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateSupplierInvoiceRequest(
    string InvoiceNumber, Guid SupplierId, Guid? PurchaseOrderId, Guid? GoodsReceiptId, Guid PayableAccountId, Guid FiscalPeriodId,
    DateOnly InvoiceDate, DateOnly DueDate, string Description, IReadOnlyList<SupplierInvoiceLineRequest> Lines);

public sealed record RecordSupplierInvoicePaymentRequest(decimal Amount, Guid CashAccountId, DateOnly PaymentDate);
