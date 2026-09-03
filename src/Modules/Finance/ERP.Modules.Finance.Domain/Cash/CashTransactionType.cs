namespace ERP.Modules.Finance.Domain.Cash;

/// <summary>The five Cash Transaction kinds (docs/specifications/usecases/finance/CashManagement.md).
/// Immutable after Create - orthogonal to Status. TransferOut/TransferIn always occur in a linked pair
/// (same TransferGroupId), one per side of a Cash Transfer between two Cash Accounts.</summary>
public enum CashTransactionType
{
    Receipt = 0,
    Payment = 1,
    TransferOut = 2,
    TransferIn = 3,
    Adjustment = 4
}
