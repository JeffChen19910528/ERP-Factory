namespace ERP.Modules.Finance.Domain.Vouchers;

/// <summary>Draft -> PendingApproval -> Posted/Rejected, Posted -> Reversed (docs/specifications/usecases/
/// finance/Voucher.md, Business Rule 1). A rejected Voucher is terminal - never re-Submittable in place,
/// mirroring "never mutate a document in-place, recreate instead" for a corrected resubmission.</summary>
public enum VoucherStatus
{
    Draft = 0,
    PendingApproval = 1,
    Posted = 2,
    Rejected = 3,
    Reversed = 4
}
