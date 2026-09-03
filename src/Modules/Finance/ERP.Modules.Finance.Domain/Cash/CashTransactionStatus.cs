namespace ERP.Modules.Finance.Domain.Cash;

/// <summary>Draft -> PendingApproval -> Posted/Rejected, Posted -> Reversed (docs/specifications/usecases/
/// finance/CashManagement.md, Business Rule 2) - the identical shape VoucherStatus already established.
/// A system-generated Cash Transaction (created automatically from an AP Payment or AR Collection) is
/// created Draft and Posted immediately - skipping Submit/Workflow approval entirely, since the
/// originating Invoice's own approval already authorized it (the same Draft-predecessor-allowed path
/// Voucher.Post/CashTransaction.Post both support for this exact reason).</summary>
public enum CashTransactionStatus
{
    Draft = 0,
    PendingApproval = 1,
    Posted = 2,
    Rejected = 3,
    Reversed = 4
}
