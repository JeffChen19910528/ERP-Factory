using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using SupplierInvoiceAggregate = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoice;

namespace ERP.Modules.Finance.Application.AccountsPayable.Mapping;

public static class SupplierInvoiceMapping
{
    public static SupplierInvoiceDto ToDto(this SupplierInvoiceAggregate invoice) =>
        new(
            invoice.Id, invoice.InvoiceNumber, invoice.SupplierId, invoice.PurchaseOrderId, invoice.GoodsReceiptId, invoice.PayableAccountId,
            invoice.FiscalPeriodId, invoice.InvoiceDate, invoice.DueDate, invoice.Description, invoice.Status.ToString(),
            invoice.MatchStatus.ToString(), invoice.WorkflowInstanceId, invoice.VoucherId, invoice.PaidAmount, invoice.TotalAmount,
            invoice.OutstandingAmount, invoice.PaymentStatus.ToString(), invoice.RejectionReason,
            invoice.Lines.Select(l => new SupplierInvoiceLineDto(l.Id, l.AccountId, l.Amount, l.Description)).ToList());
}
