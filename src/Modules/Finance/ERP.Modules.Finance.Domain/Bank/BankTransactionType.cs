namespace ERP.Modules.Finance.Domain.Bank;

/// <summary>The six Bank Transaction kinds (docs/specifications/usecases/finance/BankManagement.md, Business
/// Rule 2) - two more than CashTransactionType since bank statements routinely carry bank-initiated Fee/
/// Interest lines. Immutable after Create - orthogonal to Status. TransferOut/TransferIn always occur in a
/// linked pair (same TransferGroupId), one per side of a Bank Transfer between two Bank Accounts. Unlike
/// Cash's own Adjustment, every Bank Transaction Type carries an inherent direction - IsIncrease is always
/// resolved from Type, never caller-supplied.</summary>
public enum BankTransactionType
{
    Deposit = 0,
    Withdrawal = 1,
    TransferOut = 2,
    TransferIn = 3,
    Fee = 4,
    Interest = 5
}
