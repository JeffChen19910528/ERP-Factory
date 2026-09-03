using ERP.Modules.Finance.Domain.Vouchers.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Vouchers;

/// <summary>
/// Aggregate Root. Company-owned, owns VoucherLine children - header/owned-lines, mirrors JournalEntry's own
/// shape (docs/specifications/usecases/finance/Voucher.md). Voucher owns the accounting document and its
/// approval; Journal owns the accounting entry; Ledger owns the balance - Voucher never updates a balance
/// directly, it only ever stores a JournalEntryId reference once Posted (Business Rule 5). Create requires at
/// least 2 Lines, each Line exactly one of DebitAmount/CreditAmount positive, and the Voucher must balance
/// (Business Rule 3). VoucherNumber/VoucherType/FiscalPeriodId and every Line's AccountId are immutable after
/// Create (Constraints). Account existence/IsPostingAllowed/Active validation, FiscalPeriod.Status == Open,
/// VoucherNumber uniqueness, and every actual JournalEntry Create/Post/Reverse call are the Application
/// layer's own responsibility.
/// </summary>
public sealed class Voucher : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<VoucherLine> _lines = [];

    public string VoucherNumber { get; private set; } = null!;

    public VoucherType VoucherType { get; private set; }

    public Guid FiscalPeriodId { get; private set; }

    public DateOnly PostingDate { get; private set; }

    public string Description { get; private set; } = null!;

    public string? SourceReferenceType { get; private set; }

    public Guid? SourceReferenceId { get; private set; }

    public VoucherStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public Guid? JournalEntryId { get; private set; }

    public string? RejectionReason { get; private set; }

    public IReadOnlyCollection<VoucherLine> Lines => _lines.AsReadOnly();

    public decimal TotalDebit => _lines.Sum(l => l.DebitAmount);

    public decimal TotalCredit => _lines.Sum(l => l.CreditAmount);

    private Voucher()
    {
    }

    private Voucher(
        Guid id, Guid tenantId, Guid companyId, string voucherNumber, VoucherType voucherType, Guid fiscalPeriodId, DateOnly postingDate,
        string description, string? sourceReferenceType, Guid? sourceReferenceId, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        VoucherNumber = voucherNumber;
        VoucherType = voucherType;
        FiscalPeriodId = fiscalPeriodId;
        PostingDate = postingDate;
        Description = description;
        SourceReferenceType = sourceReferenceType;
        SourceReferenceId = sourceReferenceId;
        Status = VoucherStatus.Draft;
        MarkCreated(createdBy);
    }

    public static Voucher Create(
        Guid tenantId, Guid companyId, string voucherNumber, VoucherType voucherType, Guid fiscalPeriodId, DateOnly postingDate,
        string description, IReadOnlyCollection<VoucherLineInput> lines, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(voucherNumber))
        {
            throw new DomainException("VOUCHER_NUMBER_REQUIRED", "A Voucher Number is required.");
        }

        if (fiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("VOUCHER_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("VOUCHER_DESCRIPTION_REQUIRED", "A Description is required.");
        }

        if (lines.Count < 2)
        {
            throw new BusinessRuleViolationException("VOUCHER_MINIMUM_LINES", "A Voucher requires at least 2 Lines.");
        }

        var voucher = new Voucher(
            Guid.NewGuid(), tenantId, companyId, voucherNumber.Trim(), voucherType, fiscalPeriodId, postingDate, description.Trim(),
            sourceReferenceType: null, sourceReferenceId: null, createdBy);

        foreach (var line in lines)
        {
            voucher._lines.Add(new VoucherLine(voucher.Id, line.AccountId, line.DebitAmount, line.CreditAmount, line.CurrencyId, line.Description));
        }

        if (voucher.TotalDebit != voucher.TotalCredit)
        {
            throw new BusinessRuleViolationException(
                "VOUCHER_NOT_BALANCED", $"Total Debit ({voucher.TotalDebit}) must equal Total Credit ({voucher.TotalCredit}).");
        }

        voucher.RaiseDomainEvent(new VoucherCreated(voucher.Id, tenantId, companyId, fiscalPeriodId, voucher.TotalDebit));

        return voucher;
    }

    /// <summary>Draft -> PendingApproval. The Application layer starts a Workflow approval instance
    /// immediately after this call, then calls AttachWorkflowInstance in the same handler (Business Rule 4).</summary>
    public void Submit(Guid actorId)
    {
        if (Status != VoucherStatus.Draft)
        {
            throw new BusinessRuleViolationException("VOUCHER_INVALID_TRANSITION", "Only a Draft Voucher can be Submitted.");
        }

        Status = VoucherStatus.PendingApproval;
        MarkUpdated(actorId);
        RaiseDomainEvent(new VoucherSubmitted(Id));
    }

    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != VoucherStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("VOUCHER_INVALID_TRANSITION", "A Workflow instance can only be attached to a PendingApproval Voucher.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new VoucherWorkflowInstanceAttached(Id, workflowInstanceId));
    }

    /// <summary>Transitions PendingApproval (the normal, Workflow-approved path) or Draft (the reversal
    /// path, Business Rule 6 - a reversal is a system-generated correction of an already-approved original,
    /// so re-routing it through a second approval would be redundant, the same reasoning
    /// JournalEntry.Reverse already applies) into Posted. Only ever stores journalEntryId as a reference -
    /// never mutates a balance itself (Business Rule 5).</summary>
    public void Post(Guid journalEntryId, Guid actorId)
    {
        if (Status is not (VoucherStatus.PendingApproval or VoucherStatus.Draft))
        {
            throw new BusinessRuleViolationException("VOUCHER_INVALID_TRANSITION", "Only a PendingApproval or Draft Voucher can be Posted.");
        }

        if (journalEntryId == Guid.Empty)
        {
            throw new DomainException("VOUCHER_JOURNAL_ENTRY_REQUIRED", "A Journal Entry reference is required to Post a Voucher.");
        }

        Status = VoucherStatus.Posted;
        JournalEntryId = journalEntryId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new VoucherPosted(Id, journalEntryId));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != VoucherStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("VOUCHER_INVALID_TRANSITION", "Only a PendingApproval Voucher can be Rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("VOUCHER_REJECTION_REASON_REQUIRED", "A Rejection Reason is required.");
        }

        Status = VoucherStatus.Rejected;
        RejectionReason = reason.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new VoucherRejected(Id, RejectionReason));
    }

    /// <summary>Builds a new, separate reversing Voucher (Draft, every Line's Debit/Credit swapped,
    /// SourceReferenceType = "Finance.Voucher" pointing back at this Voucher) - the Application layer reverses
    /// the original's own JournalEntry via the pre-existing ReverseJournalEntryCommand, then Posts this
    /// reversal directly (Business Rule 6/7). Requires Status == Posted; never mutates this Voucher's own
    /// Lines.</summary>
    public Voucher CreateReversal(Guid fiscalPeriodId, DateOnly postingDate, Guid createdBy)
    {
        if (Status != VoucherStatus.Posted)
        {
            throw new BusinessRuleViolationException("VOUCHER_INVALID_TRANSITION", "Only a Posted Voucher can be Reversed.");
        }

        var reversal = new Voucher(
            Guid.NewGuid(), TenantId, CompanyId, $"REV-{VoucherNumber}", VoucherType, fiscalPeriodId, postingDate,
            $"Reversal of {Description}", "Finance.Voucher", Id, createdBy);

        foreach (var line in _lines)
        {
            reversal._lines.Add(line.ToSwapped(reversal.Id));
        }

        reversal.RaiseDomainEvent(new VoucherCreated(reversal.Id, TenantId, CompanyId, fiscalPeriodId, reversal.TotalDebit));

        return reversal;
    }

    /// <summary>Marks this original Voucher Reversed, once its own reversing Voucher has already been
    /// created and Posted (Business Rule 7) - never mutates or deletes the original Voucher's own Lines or
    /// JournalEntryId.</summary>
    public void MarkReversed(Guid reversingVoucherId, Guid actorId)
    {
        if (Status != VoucherStatus.Posted)
        {
            throw new BusinessRuleViolationException("VOUCHER_INVALID_TRANSITION", "Only a Posted Voucher can be marked Reversed.");
        }

        Status = VoucherStatus.Reversed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new VoucherReversed(Id, reversingVoucherId));
    }
}

public sealed record VoucherLineInput(Guid AccountId, decimal DebitAmount, decimal CreditAmount, Guid? CurrencyId, string? Description);
