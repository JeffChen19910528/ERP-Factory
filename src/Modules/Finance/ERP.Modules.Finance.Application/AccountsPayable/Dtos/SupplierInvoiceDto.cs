namespace ERP.Modules.Finance.Application.AccountsPayable.Dtos;

public sealed record SupplierInvoiceLineDto(Guid Id, Guid AccountId, decimal Amount, string? Description);

public sealed record SupplierInvoiceDto(
    Guid Id, string InvoiceNumber, Guid SupplierId, Guid? PurchaseOrderId, Guid? GoodsReceiptId, Guid PayableAccountId, Guid FiscalPeriodId,
    DateOnly InvoiceDate, DateOnly DueDate, string Description, string Status, string MatchStatus, Guid? WorkflowInstanceId, Guid? VoucherId,
    decimal PaidAmount, decimal TotalAmount, decimal OutstandingAmount, string PaymentStatus, string? RejectionReason,
    IReadOnlyList<SupplierInvoiceLineDto> Lines);

public sealed record SupplierInvoiceLineRequest(Guid AccountId, decimal Amount, string? Description);
