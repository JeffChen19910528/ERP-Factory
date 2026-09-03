using ERP.Modules.Finance.Domain.Bank.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Bank;

/// <summary>
/// Aggregate Root. Company-owned, flat (docs/specifications/usecases/finance/BankManagement.md). Bank
/// Management owns bank transactions only - it never updates General Ledger directly, Journal Posting
/// remains entirely inside Finance's own Voucher/JournalEntry/LedgerBalance chain (Business Rule 12): a Bank
/// Transaction only ever stores a VoucherId reference once Posted. BankAccountId/CounterpartAccountId/
/// TransactionType/Amount/FiscalPeriodId are immutable after Create. TransferOut/TransferIn always exist as
/// a linked pair sharing one TransferGroupId (Business Rule 5). Unlike CashTransaction's own Adjustment,
/// every BankTransactionType carries an inherent direction, so IsIncrease is always resolved from Type here
/// - never caller-supplied (Business Rule 2).
/// </summary>
public sealed class BankTransaction : CompanyOwnedAggregateRoot<Guid>
{
    public string TransactionNumber { get; private set; } = null!;

    public Guid BankAccountId { get; private set; }

    public BankTransactionType TransactionType { get; private set; }

    public decimal Amount { get; private set; }

    public DateOnly TransactionDate { get; private set; }

    public Guid FiscalPeriodId { get; private set; }

    public string Description { get; private set; } = null!;

    public Guid CounterpartAccountId { get; private set; }

    public Guid? CounterpartBankAccountId { get; private set; }

    public Guid? TransferGroupId { get; private set; }

    public string? SourceReferenceType { get; private set; }

    public Guid? SourceReferenceId { get; private set; }

    public BankTransactionStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public Guid? VoucherId { get; private set; }

    public string? RejectionReason { get; private set; }

    public Guid? BankStatementLineId { get; private set; }

    /// <summary>Whether this Bank Transaction increases (true) or decreases (false) its own Bank Account's
    /// balance - always resolved from TransactionType (Business Rule 2): true for Deposit/TransferIn/
    /// Interest, false for Withdrawal/TransferOut/Fee.</summary>
    public bool IsIncrease { get; private set; }

    public decimal SignedAmount => IsIncrease ? Amount : -Amount;

    private BankTransaction()
    {
    }

    private BankTransaction(
        Guid id, Guid tenantId, Guid companyId, string transactionNumber, Guid bankAccountId, BankTransactionType transactionType,
        decimal amount, DateOnly transactionDate, Guid fiscalPeriodId, string description, Guid counterpartAccountId,
        Guid? counterpartBankAccountId, Guid? transferGroupId, string? sourceReferenceType, Guid? sourceReferenceId, bool isIncrease,
        Guid createdBy)
        : base(id, tenantId, companyId)
    {
        TransactionNumber = transactionNumber;
        BankAccountId = bankAccountId;
        TransactionType = transactionType;
        Amount = amount;
        TransactionDate = transactionDate;
        FiscalPeriodId = fiscalPeriodId;
        Description = description;
        CounterpartAccountId = counterpartAccountId;
        CounterpartBankAccountId = counterpartBankAccountId;
        TransferGroupId = transferGroupId;
        SourceReferenceType = sourceReferenceType;
        SourceReferenceId = sourceReferenceId;
        IsIncrease = isIncrease;
        Status = BankTransactionStatus.Draft;
        MarkCreated(createdBy);
    }

    /// <summary>Resolves IsIncrease from TransactionType - never accepts a caller-supplied direction
    /// (Business Rule 2, the one behavioral difference from CashTransaction.Create).</summary>
    public static bool ResolveIsIncrease(BankTransactionType transactionType) => transactionType switch
    {
        BankTransactionType.Deposit or BankTransactionType.TransferIn or BankTransactionType.Interest => true,
        BankTransactionType.Withdrawal or BankTransactionType.TransferOut or BankTransactionType.Fee => false,
        _ => throw new DomainException("BANK_TRANSACTION_TYPE_INVALID", "Unknown Bank Transaction Type.")
    };

    public static BankTransaction Create(
        Guid tenantId, Guid companyId, string transactionNumber, Guid bankAccountId, BankTransactionType transactionType, decimal amount,
        DateOnly transactionDate, Guid fiscalPeriodId, string description, Guid counterpartAccountId, Guid? counterpartBankAccountId,
        Guid? transferGroupId, string? sourceReferenceType, Guid? sourceReferenceId, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(transactionNumber))
        {
            throw new DomainException("BANK_TRANSACTION_NUMBER_REQUIRED", "A Bank Transaction Number is required.");
        }

        if (bankAccountId == Guid.Empty)
        {
            throw new DomainException("BANK_TRANSACTION_ACCOUNT_REQUIRED", "A Bank Account is required.");
        }

        if (counterpartAccountId == Guid.Empty)
        {
            throw new DomainException("BANK_TRANSACTION_COUNTERPART_ACCOUNT_REQUIRED", "A counterpart Account is required.");
        }

        if (amount <= 0)
        {
            throw new BusinessRuleViolationException("BANK_TRANSACTION_AMOUNT_INVALID", "Amount must be greater than zero.");
        }

        if (fiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("BANK_TRANSACTION_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("BANK_TRANSACTION_DESCRIPTION_REQUIRED", "A Description is required.");
        }

        if (transactionType is BankTransactionType.TransferOut or BankTransactionType.TransferIn && counterpartBankAccountId is null)
        {
            throw new DomainException(
                "BANK_TRANSACTION_TRANSFER_COUNTERPART_REQUIRED", "A counterpart Bank Account is required for a Transfer.");
        }

        var isIncrease = ResolveIsIncrease(transactionType);

        var transaction = new BankTransaction(
            Guid.NewGuid(), tenantId, companyId, transactionNumber.Trim(), bankAccountId, transactionType, amount, transactionDate,
            fiscalPeriodId, description.Trim(), counterpartAccountId, counterpartBankAccountId, transferGroupId,
            sourceReferenceType, sourceReferenceId, isIncrease, createdBy);

        transaction.RaiseDomainEvent(new BankTransactionCreated(transaction.Id, tenantId, companyId, bankAccountId, amount));

        return transaction;
    }

    /// <summary>Draft -> PendingApproval, the manual-entry path only. The Application layer starts a
    /// Workflow approval instance immediately after this call, then calls AttachWorkflowInstance in the
    /// same handler (Business Rule 4, mirrors CashTransaction.Submit exactly).</summary>
    public void Submit(Guid actorId)
    {
        if (Status != BankTransactionStatus.Draft)
        {
            throw new BusinessRuleViolationException("BANK_TRANSACTION_INVALID_TRANSITION", "Only a Draft Bank Transaction can be Submitted.");
        }

        Status = BankTransactionStatus.PendingApproval;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BankTransactionSubmitted(Id));
    }

    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != BankTransactionStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "BANK_TRANSACTION_INVALID_TRANSITION", "A Workflow instance can only be attached to a PendingApproval Bank Transaction.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BankTransactionWorkflowInstanceAttached(Id, workflowInstanceId));
    }

    /// <summary>Transitions PendingApproval (the manual, Workflow-approved path) or Draft (the Transfer/
    /// reversal/reconciliation-adjustment path, already authorized by its own caller, Business Rule 5/6/10)
    /// into Posted. Only ever stores a VoucherId reference - never mutates a balance itself (Business Rule
    /// 12).</summary>
    public void Post(Guid voucherId, Guid actorId)
    {
        if (Status is not (BankTransactionStatus.PendingApproval or BankTransactionStatus.Draft))
        {
            throw new BusinessRuleViolationException(
                "BANK_TRANSACTION_INVALID_TRANSITION", "Only a PendingApproval or Draft Bank Transaction can be Posted.");
        }

        if (voucherId == Guid.Empty)
        {
            throw new DomainException("BANK_TRANSACTION_VOUCHER_REQUIRED", "A Voucher reference is required to Post a Bank Transaction.");
        }

        Status = BankTransactionStatus.Posted;
        VoucherId = voucherId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BankTransactionPosted(Id, voucherId));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != BankTransactionStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("BANK_TRANSACTION_INVALID_TRANSITION", "Only a PendingApproval Bank Transaction can be Rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("BANK_TRANSACTION_REJECTION_REASON_REQUIRED", "A Rejection Reason is required.");
        }

        Status = BankTransactionStatus.Rejected;
        RejectionReason = reason.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new BankTransactionRejected(Id, RejectionReason));
    }

    /// <summary>Builds a new, separate reversing Bank Transaction (Draft, same Amount/Accounts, IsIncrease
    /// flipped) - the Application layer reverses the original's own Voucher via the pre-existing
    /// ReverseVoucherCommand, then Posts this reversal directly (Business Rule 6, mirrors
    /// CashTransaction.CreateReversal exactly). Requires Status == Posted; never mutates this Bank
    /// Transaction's own fields.</summary>
    public BankTransaction CreateReversal(Guid fiscalPeriodId, DateOnly transactionDate, Guid createdBy)
    {
        if (Status != BankTransactionStatus.Posted)
        {
            throw new BusinessRuleViolationException("BANK_TRANSACTION_INVALID_TRANSITION", "Only a Posted Bank Transaction can be Reversed.");
        }

        var reversal = new BankTransaction(
            Guid.NewGuid(), TenantId, CompanyId, $"REV-{TransactionNumber}", BankAccountId, TransactionType, Amount, transactionDate,
            fiscalPeriodId, $"Reversal of {Description}", CounterpartAccountId, CounterpartBankAccountId, TransferGroupId,
            "Finance.BankTransaction", Id, !IsIncrease, createdBy);

        reversal.RaiseDomainEvent(new BankTransactionCreated(reversal.Id, TenantId, CompanyId, BankAccountId, Amount));

        return reversal;
    }

    /// <summary>Marks this original Bank Transaction Reversed, once its own reversing Bank Transaction has
    /// already been created and Posted (Business Rule 6) - never mutates or deletes the original's own
    /// VoucherId.</summary>
    public void MarkReversed(Guid reversingBankTransactionId, Guid actorId)
    {
        if (Status != BankTransactionStatus.Posted)
        {
            throw new BusinessRuleViolationException("BANK_TRANSACTION_INVALID_TRANSITION", "Only a Posted Bank Transaction can be marked Reversed.");
        }

        Status = BankTransactionStatus.Reversed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BankTransactionReversed(Id, reversingBankTransactionId));
    }

    /// <summary>Called by the Application layer for every matched Bank Transaction once its
    /// BankReconciliation.Complete succeeds (Business Rule 11) - a cross-aggregate side effect, never reached
    /// into directly by BankReconciliation. Also records the matched Statement Line, if any.</summary>
    public void MarkReconciled(Guid? bankStatementLineId, Guid actorId)
    {
        if (Status != BankTransactionStatus.Posted)
        {
            throw new BusinessRuleViolationException("BANK_TRANSACTION_INVALID_TRANSITION", "Only a Posted Bank Transaction can be Reconciled.");
        }

        if (bankStatementLineId is not null)
        {
            BankStatementLineId = bankStatementLineId;
        }

        MarkUpdated(actorId);
    }
}
