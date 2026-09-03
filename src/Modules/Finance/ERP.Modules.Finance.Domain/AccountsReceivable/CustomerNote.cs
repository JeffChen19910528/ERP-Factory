using ERP.Modules.Finance.Domain.AccountsReceivable.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.AccountsReceivable;

/// <summary>
/// Aggregate Root. Company-owned, owns CustomerNoteLine children - one aggregate with a NoteType
/// discriminator (Credit/Debit), mirroring Voucher's/SupplierNote's own "one aggregate + Type enum" shape
/// (docs/specifications/usecases/finance/AccountsReceivable.md, Business Rule 7). AR never updates General
/// Ledger directly - Approve only ever stores a VoucherId reference.
/// </summary>
public sealed class CustomerNote : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<CustomerNoteLine> _lines = [];

    public string NoteNumber { get; private set; } = null!;

    public CustomerNoteType NoteType { get; private set; }

    public Guid CustomerInvoiceId { get; private set; }

    public Guid FiscalPeriodId { get; private set; }

    public DateOnly PostingDate { get; private set; }

    public string Description { get; private set; } = null!;

    public CustomerNoteStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public Guid? VoucherId { get; private set; }

    public string? RejectionReason { get; private set; }

    public IReadOnlyCollection<CustomerNoteLine> Lines => _lines.AsReadOnly();

    public decimal TotalAmount => _lines.Sum(l => l.Amount);

    private CustomerNote()
    {
    }

    private CustomerNote(
        Guid id, Guid tenantId, Guid companyId, string noteNumber, CustomerNoteType noteType, Guid customerInvoiceId, Guid fiscalPeriodId,
        DateOnly postingDate, string description, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        NoteNumber = noteNumber;
        NoteType = noteType;
        CustomerInvoiceId = customerInvoiceId;
        FiscalPeriodId = fiscalPeriodId;
        PostingDate = postingDate;
        Description = description;
        Status = CustomerNoteStatus.Draft;
        MarkCreated(createdBy);
    }

    public static CustomerNote Create(
        Guid tenantId, Guid companyId, string noteNumber, CustomerNoteType noteType, Guid customerInvoiceId, Guid fiscalPeriodId,
        DateOnly postingDate, string description, IReadOnlyCollection<CustomerNoteLineInput> lines, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(noteNumber))
        {
            throw new DomainException("CUSTOMER_NOTE_NUMBER_REQUIRED", "A Note Number is required.");
        }

        if (customerInvoiceId == Guid.Empty)
        {
            throw new DomainException("CUSTOMER_NOTE_INVOICE_REQUIRED", "A Customer Invoice reference is required.");
        }

        if (fiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("CUSTOMER_NOTE_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("CUSTOMER_NOTE_DESCRIPTION_REQUIRED", "A Description is required.");
        }

        if (lines.Count < 1)
        {
            throw new BusinessRuleViolationException("CUSTOMER_NOTE_MINIMUM_LINES", "A Customer Note requires at least 1 Line.");
        }

        var note = new CustomerNote(
            Guid.NewGuid(), tenantId, companyId, noteNumber.Trim(), noteType, customerInvoiceId, fiscalPeriodId, postingDate,
            description.Trim(), createdBy);

        foreach (var line in lines)
        {
            note._lines.Add(new CustomerNoteLine(note.Id, line.AccountId, line.Amount, line.Description));
        }

        note.RaiseDomainEvent(new CustomerNoteCreated(note.Id, tenantId, companyId, fiscalPeriodId, note.TotalAmount));

        return note;
    }

    public void Submit(Guid actorId)
    {
        if (Status != CustomerNoteStatus.Draft)
        {
            throw new BusinessRuleViolationException("CUSTOMER_NOTE_INVALID_TRANSITION", "Only a Draft Customer Note can be Submitted.");
        }

        Status = CustomerNoteStatus.PendingApproval;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerNoteSubmitted(Id));
    }

    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != CustomerNoteStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "CUSTOMER_NOTE_INVALID_TRANSITION", "A Workflow instance can only be attached to a PendingApproval Customer Note.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerNoteWorkflowInstanceAttached(Id, workflowInstanceId));
    }

    public void Approve(Guid voucherId, Guid actorId)
    {
        if (Status != CustomerNoteStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("CUSTOMER_NOTE_INVALID_TRANSITION", "Only a PendingApproval Customer Note can be Approved.");
        }

        if (voucherId == Guid.Empty)
        {
            throw new DomainException("CUSTOMER_NOTE_VOUCHER_REQUIRED", "A Voucher reference is required to Approve a Customer Note.");
        }

        Status = CustomerNoteStatus.Approved;
        VoucherId = voucherId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerNoteApproved(Id, voucherId));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != CustomerNoteStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("CUSTOMER_NOTE_INVALID_TRANSITION", "Only a PendingApproval Customer Note can be Rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("CUSTOMER_NOTE_REJECTION_REASON_REQUIRED", "A Rejection Reason is required.");
        }

        Status = CustomerNoteStatus.Rejected;
        RejectionReason = reason.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerNoteRejected(Id, RejectionReason));
    }
}

public sealed record CustomerNoteLineInput(Guid AccountId, decimal Amount, string? Description);
