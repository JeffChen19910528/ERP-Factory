using ERP.Modules.Finance.Application.Bank.Dtos;
using BankAccountAggregate = global::ERP.Modules.Finance.Domain.Bank.BankAccount;
using BankReconciliationAggregate = global::ERP.Modules.Finance.Domain.Bank.BankReconciliation;
using BankStatementAggregate = global::ERP.Modules.Finance.Domain.Bank.BankStatement;
using BankStatementLineAggregate = global::ERP.Modules.Finance.Domain.Bank.BankStatementLine;
using BankTransactionAggregate = global::ERP.Modules.Finance.Domain.Bank.BankTransaction;

namespace ERP.Modules.Finance.Application.Bank.Mapping;

public static class BankMapping
{
    public static BankAccountDto ToDto(this BankAccountAggregate account) =>
        new(
            account.Id, account.AccountCode, account.AccountName, account.BankName, account.BranchName,
            BankAccountAggregate.Mask(account.AccountNumber), account.Iban, account.SwiftCode, account.LinkedGlAccountId,
            account.CurrencyId, account.OpeningBalance, account.OpeningBalanceDate, account.Status.ToString());

    public static BankTransactionDto ToDto(this BankTransactionAggregate transaction) =>
        new(
            transaction.Id, transaction.TransactionNumber, transaction.BankAccountId, transaction.TransactionType.ToString(),
            transaction.Amount, transaction.TransactionDate, transaction.FiscalPeriodId, transaction.Description,
            transaction.CounterpartAccountId, transaction.CounterpartBankAccountId, transaction.TransferGroupId,
            transaction.SourceReferenceType, transaction.SourceReferenceId, transaction.Status.ToString(), transaction.WorkflowInstanceId,
            transaction.VoucherId, transaction.RejectionReason, transaction.BankStatementLineId, transaction.IsIncrease,
            transaction.SignedAmount);

    public static BankStatementLineDto ToDto(this BankStatementLineAggregate line) =>
        new(line.Id, line.LineDate, line.Description, line.Amount, line.ExternalReference, line.MatchedBankTransactionId, line.MatchStatus.ToString());

    public static BankStatementDto ToDto(this BankStatementAggregate statement) =>
        new(
            statement.Id, statement.BankAccountId, statement.StatementDate, statement.PeriodStartDate, statement.PeriodEndDate,
            statement.OpeningBalance, statement.ClosingBalance, statement.ImportedFileName, statement.Status.ToString(),
            statement.Lines.Select(l => l.ToDto()).ToList());

    public static BankReconciliationDto ToDto(this BankReconciliationAggregate reconciliation) =>
        new(
            reconciliation.Id, reconciliation.BankAccountId, reconciliation.StatementId, reconciliation.OpeningBalance,
            reconciliation.StatementBalance, reconciliation.Status.ToString(),
            reconciliation.Lines.Select(l => new BankReconciliationLineDto(l.Id, l.BankStatementLineId, l.BankTransactionId, l.MatchType?.ToString(), l.Cleared)).ToList());
}
