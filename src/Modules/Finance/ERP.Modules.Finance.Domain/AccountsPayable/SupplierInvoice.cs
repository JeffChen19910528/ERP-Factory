using ERP.Modules.Finance.Domain.AccountsPayable.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.AccountsPayable;

/// <summary>
/// Aggregate Root. Company-owned, owns SupplierInvoiceLine children (docs/specifications/usecases/finance/
/// AccountsPayable.md). AP owns supplier liabilities; AP creates accounting vouchers through Finance's own
/// existing CreateVoucherCommand/VoucherPostingService; AP never updates General Ledger directly - Approve
/// only ever stores a VoucherId reference (Business Rule 5). Create requires at least 1 Line, every Line's
/// Amount positive, DueDate >= InvoiceDate. Account existence/IsPostingAllowed/Active validation, Supplier/
/// PurchaseOrder/GoodsReceipt cross-module validation, FiscalPeriod.Status == Open, three-way matching, and
/// every actual Voucher Create/Post call are the Application layer's own responsibility.
/// </summary>
public sealed class SupplierInvoice : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<SupplierInvoiceLine> _lines = [];

    public string InvoiceNumber { get; private set; } = null!;

    public Guid SupplierId { get; private set; }

    public Guid? PurchaseOrderId { get; private set; }

    public Guid? GoodsReceiptId { get; private set; }

    public Guid PayableAccountId { get; private set; }

    public Guid FiscalPeriodId { get; private set; }

    public DateOnly InvoiceDate { get; private set; }

    public DateOnly DueDate { get; private set; }

    public string Description { get; private set; } = null!;

    public SupplierInvoiceStatus Status { get; private set; }

    public SupplierInvoiceMatchStatus MatchStatus { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public Guid? VoucherId { get; private set; }

    public decimal PaidAmount { get; private set; }

    public string? RejectionReason { get; private set; }

    public IReadOnlyCollection<SupplierInvoiceLine> Lines => _lines.AsReadOnly();

    public decimal TotalAmount => _lines.Sum(l => l.Amount);

    public decimal OutstandingAmount => TotalAmount - PaidAmount;

    public SupplierInvoicePaymentStatus PaymentStatus =>
        PaidAmount <= 0 ? SupplierInvoicePaymentStatus.Unpaid
        : PaidAmount >= TotalAmount ? SupplierInvoicePaymentStatus.Paid
        : SupplierInvoicePaymentStatus.PartiallyPaid;

    private SupplierInvoice()
    {
    }

    private SupplierInvoice(
        Guid id, Guid tenantId, Guid companyId, string invoiceNumber, Guid supplierId, Guid? purchaseOrderId, Guid? goodsReceiptId,
        Guid payableAccountId, Guid fiscalPeriodId, DateOnly invoiceDate, DateOnly dueDate, string description, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        InvoiceNumber = invoiceNumber;
        SupplierId = supplierId;
        PurchaseOrderId = purchaseOrderId;
        GoodsReceiptId = goodsReceiptId;
        PayableAccountId = payableAccountId;
        FiscalPeriodId = fiscalPeriodId;
        InvoiceDate = invoiceDate;
        DueDate = dueDate;
        Description = description;
        Status = SupplierInvoiceStatus.Draft;
        MatchStatus = SupplierInvoiceMatchStatus.NotMatched;
        MarkCreated(createdBy);
    }

    public static SupplierInvoice Create(
        Guid tenantId, Guid companyId, string invoiceNumber, Guid supplierId, Guid? purchaseOrderId, Guid? goodsReceiptId,
        Guid payableAccountId, Guid fiscalPeriodId, DateOnly invoiceDate, DateOnly dueDate, string description,
        IReadOnlyCollection<SupplierInvoiceLineInput> lines, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(invoiceNumber))
        {
            throw new DomainException("SUPPLIER_INVOICE_NUMBER_REQUIRED", "An Invoice Number is required.");
        }

        if (supplierId == Guid.Empty)
        {
            throw new DomainException("SUPPLIER_INVOICE_SUPPLIER_REQUIRED", "A Supplier is required.");
        }

        if (payableAccountId == Guid.Empty)
        {
            throw new DomainException("SUPPLIER_INVOICE_PAYABLE_ACCOUNT_REQUIRED", "A Payable Account is required.");
        }

        if (fiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("SUPPLIER_INVOICE_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required.");
        }

        if (dueDate < invoiceDate)
        {
            throw new BusinessRuleViolationException("AP_DUE_DATE_BEFORE_INVOICE_DATE", "Due Date must not be earlier than Invoice Date.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("SUPPLIER_INVOICE_DESCRIPTION_REQUIRED", "A Description is required.");
        }

        if (lines.Count < 1)
        {
            throw new BusinessRuleViolationException("SUPPLIER_INVOICE_MINIMUM_LINES", "A Supplier Invoice requires at least 1 Line.");
        }

        var invoice = new SupplierInvoice(
            Guid.NewGuid(), tenantId, companyId, invoiceNumber.Trim(), supplierId, purchaseOrderId, goodsReceiptId, payableAccountId,
            fiscalPeriodId, invoiceDate, dueDate, description.Trim(), createdBy);

        foreach (var line in lines)
        {
            invoice._lines.Add(new SupplierInvoiceLine(invoice.Id, line.AccountId, line.Amount, line.Description, line.TaxProfileId));
        }

        invoice.RaiseDomainEvent(new SupplierInvoiceCreated(invoice.Id, tenantId, companyId, fiscalPeriodId, invoice.TotalAmount));

        return invoice;
    }

    /// <summary>Records the outcome of Three-Way Matching (Business Rule 3) - callable only while Draft, the
    /// Application layer calls this immediately before Submit within the same handler.</summary>
    public void RecordMatchResult(SupplierInvoiceMatchStatus matchStatus, Guid actorId)
    {
        if (Status != SupplierInvoiceStatus.Draft)
        {
            throw new BusinessRuleViolationException("SUPPLIER_INVOICE_INVALID_TRANSITION", "Match Status can only be recorded on a Draft Invoice.");
        }

        MatchStatus = matchStatus;
        MarkUpdated(actorId);
    }

    public void Submit(Guid actorId)
    {
        if (Status != SupplierInvoiceStatus.Draft)
        {
            throw new BusinessRuleViolationException("SUPPLIER_INVOICE_INVALID_TRANSITION", "Only a Draft Supplier Invoice can be Submitted.");
        }

        Status = SupplierInvoiceStatus.PendingApproval;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierInvoiceSubmitted(Id));
    }

    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != SupplierInvoiceStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "SUPPLIER_INVOICE_INVALID_TRANSITION", "A Workflow instance can only be attached to a PendingApproval Supplier Invoice.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierInvoiceWorkflowInstanceAttached(Id, workflowInstanceId));
    }

    /// <summary>Only ever stores voucherId as a reference - never mutates a balance itself (Business Rule
    /// 5). Called only by SupplierInvoiceWorkflowOutcomeHandler, after AccountsPayablePostingService has
    /// already created and posted the real Voucher.</summary>
    public void Approve(Guid voucherId, Guid actorId)
    {
        if (Status != SupplierInvoiceStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("SUPPLIER_INVOICE_INVALID_TRANSITION", "Only a PendingApproval Supplier Invoice can be Approved.");
        }

        if (voucherId == Guid.Empty)
        {
            throw new DomainException("SUPPLIER_INVOICE_VOUCHER_REQUIRED", "A Voucher reference is required to Approve a Supplier Invoice.");
        }

        Status = SupplierInvoiceStatus.Approved;
        VoucherId = voucherId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierInvoiceApproved(Id, voucherId));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != SupplierInvoiceStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("SUPPLIER_INVOICE_INVALID_TRANSITION", "Only a PendingApproval Supplier Invoice can be Rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("SUPPLIER_INVOICE_REJECTION_REASON_REQUIRED", "A Rejection Reason is required.");
        }

        Status = SupplierInvoiceStatus.Rejected;
        RejectionReason = reason.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierInvoiceRejected(Id, RejectionReason));
    }

    public void Cancel(Guid actorId)
    {
        if (Status is not (SupplierInvoiceStatus.Draft or SupplierInvoiceStatus.Rejected))
        {
            throw new BusinessRuleViolationException(
                "SUPPLIER_INVOICE_INVALID_TRANSITION", "Only a Draft or Rejected Supplier Invoice can be Cancelled.");
        }

        Status = SupplierInvoiceStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierInvoiceCancelled(Id));
    }

    public void RecordPayment(decimal amount, Guid actorId)
    {
        if (Status != SupplierInvoiceStatus.Approved)
        {
            throw new BusinessRuleViolationException("SUPPLIER_INVOICE_INVALID_TRANSITION", "Only an Approved Supplier Invoice can record a Payment.");
        }

        if (amount <= 0)
        {
            throw new DomainException("AP_PAYMENT_AMOUNT_INVALID", "Payment Amount must be positive.");
        }

        if (PaidAmount + amount > TotalAmount)
        {
            throw new BusinessRuleViolationException(
                "AP_PAYMENT_EXCEEDS_OUTSTANDING", $"Payment of {amount} would exceed the Outstanding Amount of {OutstandingAmount}.");
        }

        PaidAmount += amount;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierInvoicePaymentRecorded(Id, amount, PaidAmount));
    }
}

public sealed record SupplierInvoiceLineInput(Guid AccountId, decimal Amount, string? Description, Guid? TaxProfileId = null);
