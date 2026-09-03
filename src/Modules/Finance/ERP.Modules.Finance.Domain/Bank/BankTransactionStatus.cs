namespace ERP.Modules.Finance.Domain.Bank;

/// <summary>Draft -> PendingApproval -> Posted/Rejected, Posted -> Reversed (docs/specifications/usecases/
/// finance/BankManagement.md, Business Rule 2) - identical shape to CashTransactionStatus. A Bank Transfer
/// side is created Draft and Posted immediately, skipping Submit/Workflow approval entirely (Business Rule
/// 5).</summary>
public enum BankTransactionStatus
{
    Draft = 0,
    PendingApproval = 1,
    Posted = 2,
    Rejected = 3,
    Reversed = 4
}
