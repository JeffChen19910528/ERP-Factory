namespace ERP.Modules.Finance.Application.Bank.Dtos;

public sealed record BankTransactionDto(
    Guid Id, string TransactionNumber, Guid BankAccountId, string TransactionType, decimal Amount, DateOnly TransactionDate,
    Guid FiscalPeriodId, string Description, Guid CounterpartAccountId, Guid? CounterpartBankAccountId, Guid? TransferGroupId,
    string? SourceReferenceType, Guid? SourceReferenceId, string Status, Guid? WorkflowInstanceId, Guid? VoucherId,
    string? RejectionReason, Guid? BankStatementLineId, bool IsIncrease, decimal SignedAmount);
