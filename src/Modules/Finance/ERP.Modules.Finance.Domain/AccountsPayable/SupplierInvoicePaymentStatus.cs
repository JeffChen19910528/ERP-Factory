namespace ERP.Modules.Finance.Domain.AccountsPayable;

/// <summary>Computed from PaidAmount vs TotalAmount, never stored (docs/specifications/usecases/finance/
/// AccountsPayable.md, Business Rule 6).</summary>
public enum SupplierInvoicePaymentStatus
{
    Unpaid = 0,
    PartiallyPaid = 1,
    Paid = 2
}
