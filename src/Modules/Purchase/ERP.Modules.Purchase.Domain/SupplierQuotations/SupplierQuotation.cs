using ERP.Modules.Purchase.Domain.SupplierQuotations.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Purchase.Domain.SupplierQuotations;

/// <summary>Create-time input for one Supplier Quotation line. Cross-aggregate rules (every ProductId must
/// be present on the referenced Rfq's own Lines) are validated in the Application layer, not here -
/// aggregates never reference another aggregate directly (Aggregate Rules). This type only carries the
/// already-decided values; the aggregate itself guards local invariants only (line count, duplicates,
/// quantity/price/discount ranges - the latter three inside SupplierQuotationLine's own constructor).</summary>
public sealed record SupplierQuotationLineInput(Guid ProductId, decimal Quantity, decimal UnitPrice, decimal DiscountPercentage, Guid? TaxProfileId);

/// <summary>
/// Aggregate Root. The system's own record of a specific Supplier's response to an RFQ - price, discount,
/// tax, currency, delivery lead time, validity, Incoterms, and payment terms - entered by the Purchase
/// Officer, never a Supplier-facing portal submission. See
/// docs/specifications/usecases/purchase/SupplierQuotation.md for the full business-rule source. Mirrors
/// Rfq's own shape (private ctor + Create() factory, one DomainEvent per transition, lines populated once
/// at Create/Revision-replay) but integrates with Workflow for Accept/Reject, unlike Rfq - accepting a
/// Supplier's offer is a commitment-adjacent decision worth an internal review step, the same category of
/// decision Purchase Request's own Approve represents.
/// </summary>
public sealed class SupplierQuotation : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<SupplierQuotationLine> _lines = [];

    public string Code { get; private set; } = null!;

    public Guid RfqId { get; private set; }

    public Guid SupplierId { get; private set; }

    public Guid? PreviousSupplierQuotationId { get; private set; }

    public Guid CurrencyId { get; private set; }

    public decimal ExchangeRate { get; private set; }

    public DateOnly ValidUntil { get; private set; }

    public int DeliveryLeadTimeDays { get; private set; }

    public string? Incoterms { get; private set; }

    public string? PaymentTerms { get; private set; }

    public string? Remark { get; private set; }

    public SupplierQuotationStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public IReadOnlyCollection<SupplierQuotationLine> Lines => _lines.AsReadOnly();

    private SupplierQuotation()
    {
    }

    private SupplierQuotation(
        Guid id, Guid tenantId, Guid companyId, string code, Guid rfqId, Guid supplierId, Guid currencyId,
        decimal exchangeRate, DateOnly validUntil, int deliveryLeadTimeDays, string? incoterms, string? paymentTerms,
        string? remark, Guid? previousSupplierQuotationId, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        RfqId = rfqId;
        SupplierId = supplierId;
        CurrencyId = currencyId;
        ExchangeRate = exchangeRate;
        ValidUntil = validUntil;
        DeliveryLeadTimeDays = deliveryLeadTimeDays;
        Incoterms = incoterms;
        PaymentTerms = paymentTerms;
        Remark = remark;
        PreviousSupplierQuotationId = previousSupplierQuotationId;
        Status = SupplierQuotationStatus.Draft;
        MarkCreated(createdBy);
    }

    public static SupplierQuotation Create(
        Guid tenantId, Guid companyId, string code, Guid rfqId, Guid supplierId, Guid currencyId, decimal exchangeRate,
        DateOnly validUntil, DateOnly asOf, int deliveryLeadTimeDays, string? incoterms, string? paymentTerms,
        string? remark, IReadOnlyCollection<SupplierQuotationLineInput> lines, Guid createdBy,
        Guid? previousSupplierQuotationId = null)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("SUPPLIER_QUOTATION_CODE_REQUIRED", "Supplier Quotation code is required.");
        }

        if (exchangeRate <= 0)
        {
            throw new DomainException("SUPPLIER_QUOTATION_EXCHANGE_RATE_INVALID", "Exchange rate must be greater than zero.");
        }

        if (validUntil <= asOf)
        {
            throw new DomainException("SUPPLIER_QUOTATION_VALID_UNTIL_INVALID", "Valid Until must be in the future.");
        }

        if (deliveryLeadTimeDays < 0)
        {
            throw new DomainException("SUPPLIER_QUOTATION_LEAD_TIME_INVALID", "Delivery lead time cannot be negative.");
        }

        if (lines.Count == 0)
        {
            throw new BusinessRuleViolationException("SUPPLIER_QUOTATION_NO_LINES", "A Supplier Quotation requires at least one line.");
        }

        if (lines.Select(l => l.ProductId).Distinct().Count() != lines.Count)
        {
            throw new BusinessRuleViolationException("SUPPLIER_QUOTATION_LINE_DUPLICATE", "Supplier Quotation lines cannot repeat the same Product.");
        }

        var quotation = new SupplierQuotation(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), rfqId, supplierId, currencyId,
            exchangeRate, validUntil, deliveryLeadTimeDays, incoterms?.Trim(), paymentTerms?.Trim(), remark?.Trim(),
            previousSupplierQuotationId, createdBy);

        foreach (var line in lines)
        {
            quotation._lines.Add(new SupplierQuotationLine(quotation.Id, line.ProductId, line.Quantity, line.UnitPrice, line.DiscountPercentage, line.TaxProfileId));
        }

        quotation.RaiseDomainEvent(new SupplierQuotationCreated(quotation.Id, tenantId, companyId, quotation.Code, rfqId, supplierId, previousSupplierQuotationId));

        if (previousSupplierQuotationId.HasValue)
        {
            quotation.RaiseDomainEvent(new SupplierQuotationRevisionCreated(quotation.Id, previousSupplierQuotationId.Value, quotation.Code));
        }

        return quotation;
    }

    public void Submit(Guid actorId)
    {
        EnsureDraft();

        Status = SupplierQuotationStatus.Submitted;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierQuotationSubmitted(Id));
    }

    /// <summary>Called by the Application layer immediately after Submit() once the Workflow module has
    /// accepted the approval request, so this Supplier Quotation can later be matched against the
    /// ApprovalOutcomeAnnounced notification the Workflow module publishes.</summary>
    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != SupplierQuotationStatus.Submitted)
        {
            throw new BusinessRuleViolationException("SUPPLIER_QUOTATION_INVALID_TRANSITION", "A workflow instance can only be attached to a Submitted Supplier Quotation.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
    }

    /// <summary>Accept/Reject are never invoked directly from the API - they are applied by
    /// SupplierQuotationWorkflowOutcomeHandler when the Workflow module announces a final outcome for this
    /// Supplier Quotation's WorkflowInstanceId, mirroring PurchaseRequest.Approve()/Quotation.Approve()'s
    /// own precedent exactly.</summary>
    public void Accept(Guid actorId)
    {
        if (Status != SupplierQuotationStatus.Submitted)
        {
            throw new BusinessRuleViolationException("SUPPLIER_QUOTATION_INVALID_TRANSITION", "Only a Submitted Supplier Quotation can be accepted.");
        }

        Status = SupplierQuotationStatus.Accepted;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierQuotationAccepted(Id, TenantId, SupplierId));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != SupplierQuotationStatus.Submitted)
        {
            throw new BusinessRuleViolationException("SUPPLIER_QUOTATION_INVALID_TRANSITION", "Only a Submitted Supplier Quotation can be rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("SUPPLIER_QUOTATION_REJECT_REASON_REQUIRED", "A reason is required to reject a Supplier Quotation.");
        }

        Status = SupplierQuotationStatus.Rejected;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierQuotationRejected(Id, TenantId, SupplierId, reason.Trim()));
    }

    public void Cancel(Guid actorId)
    {
        if (Status is not (SupplierQuotationStatus.Draft or SupplierQuotationStatus.Submitted))
        {
            throw new BusinessRuleViolationException("SUPPLIER_QUOTATION_INVALID_TRANSITION", "Only a Draft or Submitted Supplier Quotation can be cancelled.");
        }

        Status = SupplierQuotationStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierQuotationCancelled(Id));
    }

    /// <summary>Lazily transitions a Draft/Submitted/Accepted Supplier Quotation whose ValidUntil has
    /// passed to Expired. Idempotent - a no-op otherwise. Rejected/Cancelled quotations never expire
    /// (already terminal). Called by the Application layer before evaluating any other command's own
    /// guard clause, since no background sweep exists in this pass - mirrors Rfq.ApplyExpirationIfDue
    /// exactly.</summary>
    public void ApplyExpirationIfDue(DateOnly today, Guid actorId)
    {
        if (Status is not (SupplierQuotationStatus.Draft or SupplierQuotationStatus.Submitted or SupplierQuotationStatus.Accepted))
        {
            return;
        }

        if (ValidUntil >= today)
        {
            return;
        }

        Status = SupplierQuotationStatus.Expired;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierQuotationExpired(Id));
    }

    /// <summary>Marks this Supplier Quotation as superseded by a Revision. Available from anything past
    /// Draft. A superseded quotation is always left Cancelled; re-cancelling an already-Cancelled one is a
    /// no-op (no duplicate event) - mirrors Rfq.MarkSupersededByRevision exactly.</summary>
    public void MarkSupersededByRevision(Guid actorId)
    {
        if (Status == SupplierQuotationStatus.Draft)
        {
            throw new BusinessRuleViolationException("SUPPLIER_QUOTATION_REVISION_INVALID_SOURCE", "A Draft Supplier Quotation cannot be revised - continue editing it directly instead.");
        }

        if (Status == SupplierQuotationStatus.Cancelled)
        {
            return;
        }

        Status = SupplierQuotationStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SupplierQuotationCancelled(Id));
    }

    private void EnsureDraft()
    {
        if (Status != SupplierQuotationStatus.Draft)
        {
            throw new BusinessRuleViolationException("SUPPLIER_QUOTATION_NOT_EDITABLE", "Only a Draft Supplier Quotation can be edited.");
        }
    }
}
