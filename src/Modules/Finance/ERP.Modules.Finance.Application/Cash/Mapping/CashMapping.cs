using ERP.Modules.Finance.Application.Cash.Dtos;
using CashAccountAggregate = global::ERP.Modules.Finance.Domain.Cash.CashAccount;
using CashReconciliationAggregate = global::ERP.Modules.Finance.Domain.Cash.CashReconciliation;
using CashTransactionAggregate = global::ERP.Modules.Finance.Domain.Cash.CashTransaction;

namespace ERP.Modules.Finance.Application.Cash.Mapping;

public static class CashMapping
{
    public static CashAccountDto ToDto(this CashAccountAggregate account) =>
        new(
            account.Id, account.AccountCode, account.AccountName, account.CashAccountType.ToString(), account.LinkedGlAccountId,
            account.CurrencyId, account.Custodian, account.OpeningBalance, account.Status.ToString());

    public static CashTransactionDto ToDto(this CashTransactionAggregate transaction) =>
        new(
            transaction.Id, transaction.TransactionNumber, transaction.CashAccountId, transaction.TransactionType.ToString(), transaction.Amount,
            transaction.TransactionDate, transaction.FiscalPeriodId, transaction.Description, transaction.CounterpartAccountId,
            transaction.CounterpartCashAccountId, transaction.TransferGroupId, transaction.SourceReferenceType, transaction.SourceReferenceId,
            transaction.Status.ToString(), transaction.WorkflowInstanceId, transaction.VoucherId, transaction.RejectionReason,
            transaction.CashReconciliationId);

    public static CashReconciliationDto ToDto(this CashReconciliationAggregate reconciliation) =>
        new(
            reconciliation.Id, reconciliation.CashAccountId, reconciliation.StatementDate, reconciliation.OpeningBalance,
            reconciliation.StatementBalance, reconciliation.Status.ToString(), reconciliation.ClearedBalance,
            reconciliation.Lines.Select(l => new CashReconciliationLineDto(l.Id, l.CashTransactionId, l.SignedAmount, l.Cleared)).ToList());
}
