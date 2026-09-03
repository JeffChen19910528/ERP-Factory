namespace ERP.Modules.Finance.Domain.Vouchers;

/// <summary>The four standard accounting voucher types (docs/specifications/usecases/finance/Voucher.md).
/// Immutable after Create - orthogonal to Status.</summary>
public enum VoucherType
{
    Payment = 0,
    Receipt = 1,
    Contra = 2,
    Journal = 3
}
