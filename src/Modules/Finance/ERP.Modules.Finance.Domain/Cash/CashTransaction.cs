using ERP.Modules.Finance.Domain.Cash.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Cash;

/// <summary>
/// Aggregate Root. Company-owned, flat (docs/specifications/usecases/finance/CashManagement.md). Cash owns
/// cash transactions only - Cash never updates General Ledger directly, Journal Posting remains entirely
/// inside Finance's own Voucher/JournalEntry/LedgerBalance chain (Business Rule 8): a Cash Transaction only
/// ever stores a VoucherId reference once Posted, the exact same shape Voucher itself already established
/// for JournalEntryId. CashAccountId/CounterpartAccountId/TransactionType/Amount/FiscalPeriodId are
/// immutable after Create. TransferOut/TransferIn always exist as a linked pair sharing one TransferGroupId
/// (Business Rule 4) - CounterpartCashAccountId is populated only for those two Types.
/// </summary>
public sealed class CashTransaction : CompanyOwnedAggregateRoot<Guid>
{
    public string TransactionNumber { get; private set; } = null!;

    public Guid CashAccountId { get; private set; }

    public CashTransactionType TransactionType { get; private set; }

    public decimal Amount { get; private set; }

    public DateOnly TransactionDate { get; private set; }

    public Guid FiscalPeriodId { get; private set; }

    public string Description { get; private set; } = null!;

    public Guid CounterpartAccountId { get; private set; }

    public Guid? CounterpartCashAccountId { get; private set; }

    public Guid? TransferGroupId { get; private set; }

    public string? SourceReferenceType { get; private set; }

    public Guid? SourceReferenceId { get; private set; }

    public CashTransactionStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public Guid? VoucherId { get; private set; }

    public string? RejectionReason { get; private set; }

    public Guid? CashReconciliationId { get; private set; }

    /// <summary>Whether this Cash Transaction increases (true) or decreases (false) its own Cash Account's
    /// balance - implied for Receipt/TransferIn (always true) and Payment/TransferOut (always false), but
    /// caller-supplied for Adjustment, the one Type with no inherent direction (Business Rule 4). Drives
    /// both CashPostingService's own Debit/Credit line ordering and CashReconciliationLine's own
    /// SignedAmount.</summary>
    public bool IsIncrease { get; private set; }

    public decimal SignedAmount => IsIncrease ? Amount : -Amount;

    private CashTransaction()
    {
    }

    private CashTransaction(
        Guid id, Guid tenantId, Guid companyId, string transactionNumber, Guid cashAccountId, CashTransactionType transactionType,
        decimal amount, DateOnly transactionDate, Guid fiscalPeriodId, string description, Guid counterpartAccountId,
        Guid? counterpartCashAccountId, Guid? transferGroupId, string? sourceReferenceType, Guid? sourceReferenceId, bool isIncrease, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        TransactionNumber = transactionNumber;
        CashAccountId = cashAccountId;
        TransactionType = transactionType;
        Amount = amount;
        TransactionDate = transactionDate;
        FiscalPeriodId = fiscalPeriodId;
        Description = description;
        CounterpartAccountId = counterpartAccountId;
        CounterpartCashAccountId = counterpartCashAccountId;
        TransferGroupId = transferGroupId;
        SourceReferenceType = sourceReferenceType;
        SourceReferenceId = sourceReferenceId;
        IsIncrease = isIncrease;
        Status = CashTransactionStatus.Draft;
        MarkCreated(createdBy);
    }

    public static CashTransaction Create(
        Guid tenantId, Guid companyId, string transactionNumber, Guid cashAccountId, CashTransactionType transactionType, decimal amount,
        DateOnly transactionDate, Guid fiscalPeriodId, string description, Guid counterpartAccountId, Guid? counterpartCashAccountId,
        Guid? transferGroupId, string? sourceReferenceType, Guid? sourceReferenceId, bool isIncrease, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(transactionNumber))
        {
            throw new DomainException("CASH_TRANSACTION_NUMBER_REQUIRED", "A Cash Transaction Number is required.");
        }

        if (cashAccountId == Guid.Empty)
        {
            throw new DomainException("CASH_TRANSACTION_ACCOUNT_REQUIRED", "A Cash Account is required.");
        }

        if (counterpartAccountId == Guid.Empty)
        {
            throw new DomainException("CASH_TRANSACTION_COUNTERPART_ACCOUNT_REQUIRED", "A counterpart Account is required.");
        }

        if (amount <= 0)
        {
            throw new BusinessRuleViolationException("CASH_TRANSACTION_AMOUNT_INVALID", "Amount must be greater than zero.");
        }

        if (fiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("CASH_TRANSACTION_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("CASH_TRANSACTION_DESCRIPTION_REQUIRED", "A Description is required.");
        }

        if (transactionType is CashTransactionType.TransferOut or CashTransactionType.TransferIn && counterpartCashAccountId is null)
        {
            throw new DomainException(
                "CASH_TRANSACTION_TRANSFER_COUNTERPART_REQUIRED", "A counterpart Cash Account is required for a Transfer.");
        }

        var resolvedIsIncrease = transactionType switch
        {
            CashTransactionType.Receipt or CashTransactionType.TransferIn => true,
            CashTransactionType.Payment or CashTransactionType.TransferOut => false,
            _ => isIncrease
        };

        var transaction = new CashTransaction(
            Guid.NewGuid(), tenantId, companyId, transactionNumber.Trim(), cashAccountId, transactionType, amount, transactionDate,
            fiscalPeriodId, description.Trim(), counterpartAccountId, counterpartCashAccountId, transferGroupId,
            sourceReferenceType, sourceReferenceId, resolvedIsIncrease, createdBy);

        transaction.RaiseDomainEvent(new CashTransactionCreated(transaction.Id, tenantId, companyId, cashAccountId, amount));

        return transaction;
    }

    /// <summary>Draft -> PendingApproval, the manual-entry path only. The Application layer starts a
    /// Workflow approval instance immediately after this call, then calls AttachWorkflowInstance in the
    /// same handler (Business Rule 3, mirrors Voucher.Submit exactly).</summary>
    public void Submit(Guid actorId)
    {
        if (Status != CashTransactionStatus.Draft)
        {
            throw new BusinessRuleViolationException("CASH_TRANSACTION_INVALID_TRANSITION", "Only a Draft Cash Transaction can be Submitted.");
        }

        Status = CashTransactionStatus.PendingApproval;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CashTransactionSubmitted(Id));
    }

    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != CashTransactionStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "CASH_TRANSACTION_INVALID_TRANSITION", "A Workflow instance can only be attached to a PendingApproval Cash Transaction.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CashTransactionWorkflowInstanceAttached(Id, workflowInstanceId));
    }

    /// <summary>Transitions PendingApproval (the manual, Workflow-approved path) or Draft (the
    /// system-generated path - an AP Payment/AR Collection/reversal, already authorized by its own source
    /// document, Business Rule 5) into Posted. Only ever stores a VoucherId reference - never mutates a
    /// balance itself (Business Rule 8).</summary>
    public void Post(Guid voucherId, Guid actorId)
    {
        if (Status is not (CashTransactionStatus.PendingApproval or CashTransactionStatus.Draft))
        {
            throw new BusinessRuleViolationException(
                "CASH_TRANSACTION_INVALID_TRANSITION", "Only a PendingApproval or Draft Cash Transaction can be Posted.");
        }

        if (voucherId == Guid.Empty)
        {
            throw new DomainException("CASH_TRANSACTION_VOUCHER_REQUIRED", "A Voucher reference is required to Post a Cash Transaction.");
        }

        Status = CashTransactionStatus.Posted;
        VoucherId = voucherId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CashTransactionPosted(Id, voucherId));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != CashTransactionStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("CASH_TRANSACTION_INVALID_TRANSITION", "Only a PendingApproval Cash Transaction can be Rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("CASH_TRANSACTION_REJECTION_REASON_REQUIRED", "A Rejection Reason is required.");
        }

        Status = CashTransactionStatus.Rejected;
        RejectionReason = reason.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new CashTransactionRejected(Id, RejectionReason));
    }

    /// <summary>Builds a new, separate reversing Cash Transaction (Draft, same Amount/Accounts) - the
    /// Application layer reverses the original's own Voucher via the pre-existing ReverseVoucherCommand,
    /// then Posts this reversal directly (Business Rule 6, mirrors Voucher.CreateReversal exactly). Requires
    /// Status == Posted; never mutates this Cash Transaction's own fields.</summary>
    public CashTransaction CreateReversal(Guid fiscalPeriodId, DateOnly transactionDate, Guid createdBy)
    {
        if (Status != CashTransactionStatus.Posted)
        {
            throw new BusinessRuleViolationException("CASH_TRANSACTION_INVALID_TRANSITION", "Only a Posted Cash Transaction can be Reversed.");
        }

        var reversal = new CashTransaction(
            Guid.NewGuid(), TenantId, CompanyId, $"REV-{TransactionNumber}", CashAccountId, TransactionType, Amount, transactionDate,
            fiscalPeriodId, $"Reversal of {Description}", CounterpartAccountId, CounterpartCashAccountId, TransferGroupId,
            "Finance.CashTransaction", Id, !IsIncrease, createdBy);

        reversal.RaiseDomainEvent(new CashTransactionCreated(reversal.Id, TenantId, CompanyId, CashAccountId, Amount));

        return reversal;
    }

    /// <summary>Marks this original Cash Transaction Reversed, once its own reversing Cash Transaction has
    /// already been created and Posted (Business Rule 6) - never mutates or deletes the original's own
    /// VoucherId.</summary>
    public void MarkReversed(Guid reversingCashTransactionId, Guid actorId)
    {
        if (Status != CashTransactionStatus.Posted)
        {
            throw new BusinessRuleViolationException("CASH_TRANSACTION_INVALID_TRANSITION", "Only a Posted Cash Transaction can be marked Reversed.");
        }

        Status = CashTransactionStatus.Reversed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CashTransactionReversed(Id, reversingCashTransactionId));
    }

    /// <summary>Called by CashReconciliation.Complete for every Cash Transaction it clears (Business Rule
    /// 7) - a cross-aggregate side effect the Application layer applies after the Reconciliation aggregate
    /// itself validates successfully, never reached into directly by CashReconciliation.</summary>
    public void MarkReconciled(Guid cashReconciliationId, Guid actorId)
    {
        if (Status != CashTransactionStatus.Posted)
        {
            throw new BusinessRuleViolationException("CASH_TRANSACTION_INVALID_TRANSITION", "Only a Posted Cash Transaction can be Reconciled.");
        }

        CashReconciliationId = cashReconciliationId;
        MarkUpdated(actorId);
    }
}
