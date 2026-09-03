using ERP.Modules.Finance.Domain.AccountsReceivable.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.AccountsReceivable;

/// <summary>
/// Aggregate Root. Company-owned, owns CustomerInvoiceLine children (docs/specifications/usecases/finance/
/// AccountsReceivable.md) - the structural mirror image of SupplierInvoice. AR owns customer receivables; AR
/// creates accounting vouchers through Finance's own existing CreateVoucherCommand/VoucherPostingService; AR
/// never updates General Ledger directly - Approve only ever stores a VoucherId reference (Business Rule 5).
/// Create requires at least 1 Line, every Line's Amount positive, DueDate >= InvoiceDate. Account existence/
/// IsPostingAllowed/Active validation, Customer/InvoiceRequest cross-module validation,
/// FiscalPeriod.Status == Open, Invoice Request matching, and every actual Voucher Create/Post call are the
/// Application layer's own responsibility.
/// </summary>
public sealed class CustomerInvoice : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<CustomerInvoiceLine> _lines = [];

    public string InvoiceNumber { get; private set; } = null!;

    public Guid CustomerId { get; private set; }

    public Guid? InvoiceRequestId { get; private set; }

    public Guid ReceivableAccountId { get; private set; }

    public Guid FiscalPeriodId { get; private set; }

    public DateOnly InvoiceDate { get; private set; }

    public DateOnly DueDate { get; private set; }

    public string Description { get; private set; } = null!;

    public CustomerInvoiceStatus Status { get; private set; }

    public CustomerInvoiceMatchStatus MatchStatus { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public Guid? VoucherId { get; private set; }

    public decimal ReceivedAmount { get; private set; }

    public string? RejectionReason { get; private set; }

    public IReadOnlyCollection<CustomerInvoiceLine> Lines => _lines.AsReadOnly();

    public decimal TotalAmount => _lines.Sum(l => l.Amount);

    public decimal OutstandingAmount => TotalAmount - ReceivedAmount;

    public CustomerInvoiceCollectionStatus CollectionStatus =>
        ReceivedAmount <= 0 ? CustomerInvoiceCollectionStatus.Uncollected
        : ReceivedAmount >= TotalAmount ? CustomerInvoiceCollectionStatus.Collected
        : CustomerInvoiceCollectionStatus.PartiallyCollected;

    private CustomerInvoice()
    {
    }

    private CustomerInvoice(
        Guid id, Guid tenantId, Guid companyId, string invoiceNumber, Guid customerId, Guid? invoiceRequestId, Guid receivableAccountId,
        Guid fiscalPeriodId, DateOnly invoiceDate, DateOnly dueDate, string description, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        InvoiceNumber = invoiceNumber;
        CustomerId = customerId;
        InvoiceRequestId = invoiceRequestId;
        ReceivableAccountId = receivableAccountId;
        FiscalPeriodId = fiscalPeriodId;
        InvoiceDate = invoiceDate;
        DueDate = dueDate;
        Description = description;
        Status = CustomerInvoiceStatus.Draft;
        MatchStatus = CustomerInvoiceMatchStatus.NotMatched;
        MarkCreated(createdBy);
    }

    public static CustomerInvoice Create(
        Guid tenantId, Guid companyId, string invoiceNumber, Guid customerId, Guid? invoiceRequestId, Guid receivableAccountId,
        Guid fiscalPeriodId, DateOnly invoiceDate, DateOnly dueDate, string description, IReadOnlyCollection<CustomerInvoiceLineInput> lines,
        Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(invoiceNumber))
        {
            throw new DomainException("CUSTOMER_INVOICE_NUMBER_REQUIRED", "An Invoice Number is required.");
        }

        if (customerId == Guid.Empty)
        {
            throw new DomainException("CUSTOMER_INVOICE_CUSTOMER_REQUIRED", "A Customer is required.");
        }

        if (receivableAccountId == Guid.Empty)
        {
            throw new DomainException("CUSTOMER_INVOICE_RECEIVABLE_ACCOUNT_REQUIRED", "A Receivable Account is required.");
        }

        if (fiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("CUSTOMER_INVOICE_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required.");
        }

        if (dueDate < invoiceDate)
        {
            throw new BusinessRuleViolationException("AR_DUE_DATE_BEFORE_INVOICE_DATE", "Due Date must not be earlier than Invoice Date.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("CUSTOMER_INVOICE_DESCRIPTION_REQUIRED", "A Description is required.");
        }

        if (lines.Count < 1)
        {
            throw new BusinessRuleViolationException("CUSTOMER_INVOICE_MINIMUM_LINES", "A Customer Invoice requires at least 1 Line.");
        }

        var invoice = new CustomerInvoice(
            Guid.NewGuid(), tenantId, companyId, invoiceNumber.Trim(), customerId, invoiceRequestId, receivableAccountId, fiscalPeriodId,
            invoiceDate, dueDate, description.Trim(), createdBy);

        foreach (var line in lines)
        {
            invoice._lines.Add(new CustomerInvoiceLine(invoice.Id, line.AccountId, line.Amount, line.Description, line.TaxProfileId));
        }

        invoice.RaiseDomainEvent(new CustomerInvoiceCreated(invoice.Id, tenantId, companyId, fiscalPeriodId, invoice.TotalAmount));

        return invoice;
    }

    /// <summary>Records the outcome of Invoice Request Matching (Business Rule 3) - callable only while
    /// Draft, the Application layer calls this immediately before Submit within the same handler.</summary>
    public void RecordMatchResult(CustomerInvoiceMatchStatus matchStatus, Guid actorId)
    {
        if (Status != CustomerInvoiceStatus.Draft)
        {
            throw new BusinessRuleViolationException("CUSTOMER_INVOICE_INVALID_TRANSITION", "Match Status can only be recorded on a Draft Invoice.");
        }

        MatchStatus = matchStatus;
        MarkUpdated(actorId);
    }

    public void Submit(Guid actorId)
    {
        if (Status != CustomerInvoiceStatus.Draft)
        {
            throw new BusinessRuleViolationException("CUSTOMER_INVOICE_INVALID_TRANSITION", "Only a Draft Customer Invoice can be Submitted.");
        }

        Status = CustomerInvoiceStatus.PendingApproval;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerInvoiceSubmitted(Id));
    }

    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != CustomerInvoiceStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "CUSTOMER_INVOICE_INVALID_TRANSITION", "A Workflow instance can only be attached to a PendingApproval Customer Invoice.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerInvoiceWorkflowInstanceAttached(Id, workflowInstanceId));
    }

    /// <summary>Only ever stores voucherId as a reference - never mutates a balance itself (Business Rule
    /// 5). Called only by CustomerInvoiceWorkflowOutcomeHandler, after AccountsReceivablePostingService has
    /// already created and posted the real Voucher.</summary>
    public void Approve(Guid voucherId, Guid actorId)
    {
        if (Status != CustomerInvoiceStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("CUSTOMER_INVOICE_INVALID_TRANSITION", "Only a PendingApproval Customer Invoice can be Approved.");
        }

        if (voucherId == Guid.Empty)
        {
            throw new DomainException("CUSTOMER_INVOICE_VOUCHER_REQUIRED", "A Voucher reference is required to Approve a Customer Invoice.");
        }

        Status = CustomerInvoiceStatus.Approved;
        VoucherId = voucherId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerInvoiceApproved(Id, voucherId));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != CustomerInvoiceStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("CUSTOMER_INVOICE_INVALID_TRANSITION", "Only a PendingApproval Customer Invoice can be Rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("CUSTOMER_INVOICE_REJECTION_REASON_REQUIRED", "A Rejection Reason is required.");
        }

        Status = CustomerInvoiceStatus.Rejected;
        RejectionReason = reason.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerInvoiceRejected(Id, RejectionReason));
    }

    public void Cancel(Guid actorId)
    {
        if (Status is not (CustomerInvoiceStatus.Draft or CustomerInvoiceStatus.Rejected))
        {
            throw new BusinessRuleViolationException(
                "CUSTOMER_INVOICE_INVALID_TRANSITION", "Only a Draft or Rejected Customer Invoice can be Cancelled.");
        }

        Status = CustomerInvoiceStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerInvoiceCancelled(Id));
    }

    public void RecordCollection(decimal amount, Guid actorId)
    {
        if (Status != CustomerInvoiceStatus.Approved)
        {
            throw new BusinessRuleViolationException("CUSTOMER_INVOICE_INVALID_TRANSITION", "Only an Approved Customer Invoice can record a Collection.");
        }

        if (amount <= 0)
        {
            throw new DomainException("AR_COLLECTION_AMOUNT_INVALID", "Collection Amount must be positive.");
        }

        if (ReceivedAmount + amount > TotalAmount)
        {
            throw new BusinessRuleViolationException(
                "AR_COLLECTION_EXCEEDS_OUTSTANDING", $"Collection of {amount} would exceed the Outstanding Amount of {OutstandingAmount}.");
        }

        ReceivedAmount += amount;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CustomerInvoiceCollectionRecorded(Id, amount, ReceivedAmount));
    }
}

public sealed record CustomerInvoiceLineInput(Guid AccountId, decimal Amount, string? Description, Guid? TaxProfileId = null);
