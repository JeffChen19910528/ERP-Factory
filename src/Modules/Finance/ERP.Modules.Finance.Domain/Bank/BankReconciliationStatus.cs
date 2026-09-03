namespace ERP.Modules.Finance.Domain.Bank;

/// <summary>Draft -> Completed (terminal) (docs/specifications/usecases/finance/BankManagement.md, Business
/// Rule 9), mirrors ReconciliationStatus (Cash) exactly.</summary>
public enum BankReconciliationStatus
{
    Draft = 0,
    Completed = 1
}
