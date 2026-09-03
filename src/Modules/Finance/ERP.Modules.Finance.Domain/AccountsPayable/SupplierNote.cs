using ERP.Modules.Finance.Domain.AccountsPayable.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.AccountsPayable;

/// <summary>
/// Aggregate Root. Company-owned, owns SupplierNoteLine children - one aggregate with a NoteType
/// discriminator (Credit/Debit), mirroring Voucher's own "one aggregate + Type enum" shape rather than two
/// near-identical classes (docs/specifications/usecases/finance/AccountsPayable.md, Business Rule 7). AP
/// never updates General Ledger directly - Approve only ever stores a VoucherId reference.
/// </summary>
public sealed class SupplierNote : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<SupplierNoteLine> _lines = [];

    public string NoteNumber { get; private set; } = null!;

    public SupplierNoteType NoteType { get; private set; }

    public Guid SupplierInvoiceId { get; private set; }

    public Guid FiscalPeriodId { get; private set; }

    public DateOnly PostingDate { get; private set; }

    public string Description { get; private set; } = null!;

    public SupplierNoteStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public Guid? VoucherId { get; private set; }

    public string? RejectionReason { get; private set; }

    public IReadOnlyCollection<SupplierNoteLine> Lines => _lines.AsReadOnly();

    public decimal TotalAmount => _lines.Sum(l => l.Amount);

    private SupplierNote()
    {
    }

    private SupplierNote(
        Guid id, Guid tenantId, Guid companyId, string noteNumber, SupplierNoteType noteType, Guid supplierInvoiceId, Guid fiscalPeriodId,
        DateOnly postingDate, string description, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        NoteNumber = noteNumber;
        NoteType = noteType;
        SupplierInvoiceId = supplierInvoiceId;
        FiscalPeriodId = fiscalPeriodId;
        PostingDate = postingDate;
        Description = description;
        Status = SupplierNoteStatus.Draft;
        MarkCreated(createdBy);
    }

    public static SupplierNote Create(
        Guid tenantId, Guid companyId, string noteNumber, SupplierNoteType noteType, Guid supplierInvoiceId, Guid fiscalPeriodId,
        DateOnly postingDate, string description, IReadOnlyCollection<SupplierNoteLineInput> lines, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(noteNumber))
        {
            throw new DomainException("SUPPLIER_NOTE_NUMBER_REQUIRED", "A Note Number is required.");
        }

        if (supplierInvoiceId == Guid.Empty)
        {
            throw new DomainException("SUPPLIER_NOTE_INVOICE_REQUIRED", "A Supplier Invoice reference is required.");
        }

        if (fiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("SUPPLIER_NOTE_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("SUPPLIER_NOTE_DESCRIPTION_REQUIRED", "A Description is required.");
        }

        if (lines.Count < 1)
        {
            throw new BusinessRuleViolationException("SUPPLIER_NOTE_MINIMUM_LINES", "A Supplier Note requires at least 1 Line.");
        }

        var note = new SupplierNote(
            Guid.NewGuid(), tenantId, companyId, noteNumber.Trim(), noteType, supplierInvoiceId, fiscalPeriodId, postingDate,
            description.Trim(), createdBy);

        foreach (var line in lines)
        {
            note._lines.Add(new SupplierNoteLine(note.Id, line.AccountId, line.Amount, line.Description));
        }

        note.RaiseDomainEvent(new SupplierNoteCreated(note.Id, tenantId, companyId, fiscalPeriodId, note.TotalAmount));

        return note;
    }

    public void Submit(Guid actorId)
    {
        if (Status != SupplierNoteStatus.Draft)
        {
            throw new BusinessRuleViolationException("SUPPLIER_NOTE_INVALID_TRANSITION", "Only a Draft Supplier Note can be Submitted.");
        }

        Status = SupplierNoteStatus.PendingApproval;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierNoteSubmitted(Id));
    }

    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != SupplierNoteStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "SUPPLIER_NOTE_INVALID_TRANSITION", "A Workflow instance can only be attached to a PendingApproval Supplier Note.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierNoteWorkflowInstanceAttached(Id, workflowInstanceId));
    }

    public void Approve(Guid voucherId, Guid actorId)
    {
        if (Status != SupplierNoteStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("SUPPLIER_NOTE_INVALID_TRANSITION", "Only a PendingApproval Supplier Note can be Approved.");
        }

        if (voucherId == Guid.Empty)
        {
            throw new DomainException("SUPPLIER_NOTE_VOUCHER_REQUIRED", "A Voucher reference is required to Approve a Supplier Note.");
        }

        Status = SupplierNoteStatus.Approved;
        VoucherId = voucherId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierNoteApproved(Id, voucherId));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != SupplierNoteStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("SUPPLIER_NOTE_INVALID_TRANSITION", "Only a PendingApproval Supplier Note can be Rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("SUPPLIER_NOTE_REJECTION_REASON_REQUIRED", "A Rejection Reason is required.");
        }

        Status = SupplierNoteStatus.Rejected;
        RejectionReason = reason.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierNoteRejected(Id, RejectionReason));
    }
}

public sealed record SupplierNoteLineInput(Guid AccountId, decimal Amount, string? Description);
