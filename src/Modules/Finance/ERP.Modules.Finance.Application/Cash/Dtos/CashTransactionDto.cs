namespace ERP.Modules.Finance.Application.Cash.Dtos;

public sealed record CashTransactionDto(
    Guid Id, string TransactionNumber, Guid CashAccountId, string TransactionType, decimal Amount, DateOnly TransactionDate,
    Guid FiscalPeriodId, string Description, Guid CounterpartAccountId, Guid? CounterpartCashAccountId, Guid? TransferGroupId,
    string? SourceReferenceType, Guid? SourceReferenceId, string Status, Guid? WorkflowInstanceId, Guid? VoucherId,
    string? RejectionReason, Guid? CashReconciliationId);
