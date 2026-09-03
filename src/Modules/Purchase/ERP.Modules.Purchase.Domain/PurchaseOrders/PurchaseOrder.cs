using ERP.Modules.Purchase.Domain.PurchaseOrders.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Purchase.Domain.PurchaseOrders;

/// <summary>Create-time input for one Purchase Order line. Cross-aggregate rules (every
/// SourceSupplierQuotationLineId belongs to the one referenced Supplier Quotation, OrderQuantity within
/// remaining outstanding bounds, Product/Warehouse/Currency/Tax existence and Active state) are validated in
/// the Application layer, not here - aggregates never reference another aggregate directly (Aggregate
/// Rules). This type only carries already-decided values; the aggregate itself guards local invariants only
/// (line count, duplicates, quantity/price/discount ranges - the latter inside PurchaseOrderLine's own
/// constructor).</summary>
public sealed record PurchaseOrderLineInput(Guid? SourceSupplierQuotationLineId, Guid ProductId, Guid WarehouseId, decimal Quantity, decimal UnitPrice, decimal DiscountPercentage, Guid? TaxProfileId);

/// <summary>
/// Aggregate Root. The first Purchase-module document representing a binding external commitment to a
/// Supplier - created either from an Accepted Supplier Quotation (SourceSupplierQuotationId set) or manually
/// (null). See docs/specifications/usecases/purchase/PurchaseOrder.md for the full business-rule source.
/// Mirrors SupplierQuotation's own shape (private ctor + Create() factory, one DomainEvent per transition,
/// lines populated once at Create/Revision-replay) and integrates with Workflow for Approve/Reject exactly
/// like SupplierQuotation - approving a Purchase Order is the point the company is actually committed to the
/// Supplier, the single most consequential transition in the Purchase module's transactional core so far.
/// </summary>
public sealed class PurchaseOrder : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<PurchaseOrderLine> _lines = [];

    public string Code { get; private set; } = null!;

    /// <summary>Null on a Manual Purchase Order. Same-module/same-schema reference to SupplierQuotation,
    /// not a boundary crossing.</summary>
    public Guid? SourceSupplierQuotationId { get; private set; }

    public Guid SupplierId { get; private set; }

    public Guid BuyerId { get; private set; }

    public string BuyerName { get; private set; } = null!;

    public Guid? PreviousPurchaseOrderId { get; private set; }

    public Guid CurrencyId { get; private set; }

    public decimal ExchangeRate { get; private set; }

    public DateOnly ExpectedDeliveryDate { get; private set; }

    public string? Incoterms { get; private set; }

    public string? PaymentTerms { get; private set; }

    public string? Remark { get; private set; }

    public PurchaseOrderStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public IReadOnlyCollection<PurchaseOrderLine> Lines => _lines.AsReadOnly();

    private PurchaseOrder()
    {
    }

    private PurchaseOrder(
        Guid id, Guid tenantId, Guid companyId, string code, Guid? sourceSupplierQuotationId, Guid supplierId,
        Guid buyerId, string buyerName, Guid currencyId, decimal exchangeRate, DateOnly expectedDeliveryDate,
        string? incoterms, string? paymentTerms, string? remark, Guid? previousPurchaseOrderId, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        SourceSupplierQuotationId = sourceSupplierQuotationId;
        SupplierId = supplierId;
        BuyerId = buyerId;
        BuyerName = buyerName;
        CurrencyId = currencyId;
        ExchangeRate = exchangeRate;
        ExpectedDeliveryDate = expectedDeliveryDate;
        Incoterms = incoterms;
        PaymentTerms = paymentTerms;
        Remark = remark;
        PreviousPurchaseOrderId = previousPurchaseOrderId;
        Status = PurchaseOrderStatus.Draft;
        MarkCreated(createdBy);
    }

    public static PurchaseOrder Create(
        Guid tenantId, Guid companyId, string code, Guid? sourceSupplierQuotationId, Guid supplierId, Guid buyerId,
        string buyerName, Guid currencyId, decimal exchangeRate, DateOnly expectedDeliveryDate, string? incoterms,
        string? paymentTerms, string? remark, IReadOnlyCollection<PurchaseOrderLineInput> lines, Guid createdBy,
        Guid? previousPurchaseOrderId = null)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("PURCHASE_ORDER_CODE_REQUIRED", "Purchase Order code is required.");
        }

        if (supplierId == Guid.Empty)
        {
            throw new DomainException("PURCHASE_ORDER_SUPPLIER_REQUIRED", "Supplier is required.");
        }

        if (buyerId == Guid.Empty)
        {
            throw new DomainException("PURCHASE_ORDER_BUYER_REQUIRED", "Buyer is required.");
        }

        if (string.IsNullOrWhiteSpace(buyerName))
        {
            throw new DomainException("PURCHASE_ORDER_BUYER_NAME_REQUIRED", "Buyer name is required.");
        }

        if (exchangeRate <= 0)
        {
            throw new DomainException("PURCHASE_ORDER_EXCHANGE_RATE_INVALID", "Exchange rate must be greater than zero.");
        }

        if (lines.Count == 0)
        {
            throw new BusinessRuleViolationException("PURCHASE_ORDER_NO_LINES", "A Purchase Order requires at least one line.");
        }

        if (lines.Select(l => l.ProductId).Distinct().Count() != lines.Count)
        {
            throw new BusinessRuleViolationException("PURCHASE_ORDER_LINE_DUPLICATE", "Purchase Order lines cannot repeat the same Product.");
        }

        var order = new PurchaseOrder(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), sourceSupplierQuotationId, supplierId,
            buyerId, buyerName.Trim(), currencyId, exchangeRate, expectedDeliveryDate, incoterms?.Trim(),
            paymentTerms?.Trim(), remark?.Trim(), previousPurchaseOrderId, createdBy);

        foreach (var line in lines)
        {
            order._lines.Add(new PurchaseOrderLine(
                order.Id, line.SourceSupplierQuotationLineId, line.ProductId, line.WarehouseId, line.Quantity,
                line.UnitPrice, line.DiscountPercentage, line.TaxProfileId));
        }

        order.RaiseDomainEvent(new PurchaseOrderCreated(order.Id, tenantId, companyId, order.Code, sourceSupplierQuotationId, supplierId, previousPurchaseOrderId));

        if (previousPurchaseOrderId.HasValue)
        {
            order.RaiseDomainEvent(new PurchaseOrderRevisionCreated(order.Id, previousPurchaseOrderId.Value, order.Code));
        }

        return order;
    }

    public void Submit(Guid actorId)
    {
        EnsureDraft();

        Status = PurchaseOrderStatus.Submitted;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PurchaseOrderSubmitted(Id));
    }

    /// <summary>Called by the Application layer immediately after Submit() once the Workflow module has
    /// accepted the approval request, so this Purchase Order can later be matched against the
    /// ApprovalOutcomeAnnounced notification the Workflow module publishes.</summary>
    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != PurchaseOrderStatus.Submitted)
        {
            throw new BusinessRuleViolationException("PURCHASE_ORDER_INVALID_TRANSITION", "A workflow instance can only be attached to a Submitted Purchase Order.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
    }

    /// <summary>Approve/Reject are never invoked directly from the API - they are applied by
    /// PurchaseOrderWorkflowOutcomeHandler when the Workflow module announces a final outcome for this
    /// Purchase Order's WorkflowInstanceId, mirroring SupplierQuotation.Accept()/PurchaseRequest.Approve()'s
    /// own precedent exactly. This is the point the company is actually committed to the Supplier.</summary>
    public void Approve(Guid actorId)
    {
        if (Status != PurchaseOrderStatus.Submitted)
        {
            throw new BusinessRuleViolationException("PURCHASE_ORDER_INVALID_TRANSITION", "Only a Submitted Purchase Order can be approved.");
        }

        Status = PurchaseOrderStatus.Approved;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PurchaseOrderApproved(Id, TenantId, BuyerName));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != PurchaseOrderStatus.Submitted)
        {
            throw new BusinessRuleViolationException("PURCHASE_ORDER_INVALID_TRANSITION", "Only a Submitted Purchase Order can be rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("PURCHASE_ORDER_REJECT_REASON_REQUIRED", "A reason is required to reject a Purchase Order.");
        }

        Status = PurchaseOrderStatus.Rejected;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PurchaseOrderRejected(Id, TenantId, BuyerName, reason.Trim()));
    }

    /// <summary>Available from Draft, Submitted, or Approved - a Buyer may still need to call off an order
    /// even after Approval (Supplier capacity withdrawn, business need disappeared) as long as nothing has
    /// been received against it yet. Blocked once any line has ReceivedQuantity greater than zero - always
    /// satisfied today since no command in this pass ever changes ReceivedQuantity, stated for forward
    /// consistency with the future Goods Receipt feature.</summary>
    public void Cancel(Guid actorId)
    {
        if (Status is not (PurchaseOrderStatus.Draft or PurchaseOrderStatus.Submitted or PurchaseOrderStatus.Approved))
        {
            throw new BusinessRuleViolationException("PURCHASE_ORDER_INVALID_TRANSITION", "Only a Draft, Submitted, or Approved Purchase Order can be cancelled.");
        }

        if (_lines.Any(l => l.ReceivedQuantity > 0))
        {
            throw new BusinessRuleViolationException("PURCHASE_ORDER_CANCEL_BLOCKED_RECEIVED", "A Purchase Order with recorded receipts cannot be cancelled - use a Purchase Return instead.");
        }

        Status = PurchaseOrderStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PurchaseOrderCancelled(Id));
    }

    /// <summary>Marks this Purchase Order as superseded by a Revision. Not available from Draft (the Buyer
    /// simply keeps editing the Draft directly instead). A superseded order is always left Cancelled;
    /// re-cancelling an already-Cancelled one is a no-op (no duplicate event) - mirrors
    /// SupplierQuotation.MarkSupersededByRevision exactly.</summary>
    public void MarkSupersededByRevision(Guid actorId)
    {
        if (Status == PurchaseOrderStatus.Draft)
        {
            throw new BusinessRuleViolationException("PURCHASE_ORDER_REVISION_INVALID_SOURCE", "A Draft Purchase Order cannot be revised - continue editing it directly instead.");
        }

        if (Status == PurchaseOrderStatus.Cancelled)
        {
            return;
        }

        Status = PurchaseOrderStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PurchaseOrderCancelled(Id));
    }

    private void EnsureDraft()
    {
        if (Status != PurchaseOrderStatus.Draft)
        {
            throw new BusinessRuleViolationException("PURCHASE_ORDER_NOT_EDITABLE", "Only a Draft Purchase Order can be edited.");
        }
    }
}
