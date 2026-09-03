using ERP.Modules.Sales.Domain.SalesOrders.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using ERP.SharedKernel.ValueObjects;

namespace ERP.Modules.Sales.Domain.SalesOrders;

/// <summary>
/// Aggregate Root - the flagship of Phase 3 per docs/specifications/usecases/sales/CreateSalesOrder.md:
/// "A Sales Order represents a legally valid business transaction." Follows the reference shape
/// established by src/Modules/MasterData/Customer. Business rules (Customer must be Active, Product
/// must be Active/Saleable, Products cannot repeat, Delivery Date >= Order Date, Quantity > 0,
/// Price >= 0, Discount 0-100) are enforced partly here (line/date invariants) and partly by the
/// Application layer's cross-module HTTP validation (Customer/Product/Warehouse/Currency/Tax/PriceList
/// state - an Aggregate cannot itself call another module's API without breaking Clean Architecture's
/// Domain-has-zero-infrastructure-references rule).
/// </summary>
public sealed class SalesOrder : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<SalesOrderLine> _lines = [];

    public string Code { get; private set; } = null!;

    public Guid CustomerId { get; private set; }

    public Guid WarehouseId { get; private set; }

    public Guid CurrencyId { get; private set; }

    public Guid? PriceListId { get; private set; }

    public decimal ExchangeRate { get; private set; }

    public DateOnly OrderDate { get; private set; }

    public DateOnly DeliveryDate { get; private set; }

    public Guid? SalespersonId { get; private set; }

    public Guid? DepartmentId { get; private set; }

    public Guid? ProjectId { get; private set; }

    public Guid? SourceQuotationId { get; private set; }

    public string? Remark { get; private set; }

    public SalesOrderStatus Status { get; private set; }

    /// <summary>Header-level discount per docs/metadata/document-types/sales-order.metadata.md's
    /// Discount Rules ("Header Discount Supported", "Maximum Document Discount 20%"). Applied on top of
    /// each line's own discount - see DiscountPolicyEvaluator for how the combined ceiling is enforced.</summary>
    public Percentage DocumentDiscountPercentage { get; private set; } = Percentage.Zero;

    public IReadOnlyCollection<SalesOrderLine> Lines => _lines.AsReadOnly();

    public decimal LinesSubtotal => _lines.Sum(l => l.LineTotal);

    /// <summary>Header discount applied after summing line totals (docs/knowledge/sales/sales-domain-knowledge.md's
    /// pricing order: Price -> Discount -> Promotion -> Tax -> Total; Promotion is out of scope - see README).</summary>
    public decimal TotalAmount => LinesSubtotal * (1 - DocumentDiscountPercentage.Value / 100m) + _lines.Sum(l => l.TaxAmount);

    private SalesOrder()
    {
    }

    private SalesOrder(
        Guid id, Guid tenantId, Guid companyId, string code, Guid customerId, Guid warehouseId, Guid currencyId,
        Guid? priceListId, decimal exchangeRate, DateOnly orderDate, DateOnly deliveryDate, Guid? salespersonId,
        Guid? departmentId, Guid? projectId, Guid? sourceQuotationId, string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        CustomerId = customerId;
        WarehouseId = warehouseId;
        CurrencyId = currencyId;
        PriceListId = priceListId;
        ExchangeRate = exchangeRate;
        OrderDate = orderDate;
        DeliveryDate = deliveryDate;
        SalespersonId = salespersonId;
        DepartmentId = departmentId;
        ProjectId = projectId;
        SourceQuotationId = sourceQuotationId;
        Remark = remark;
        Status = SalesOrderStatus.Draft;
        MarkCreated(createdBy);
    }

    public static SalesOrder Create(
        Guid tenantId, Guid companyId, string code, Guid customerId, Guid warehouseId, Guid currencyId,
        Guid? priceListId, decimal exchangeRate, DateOnly orderDate, DateOnly deliveryDate, Guid? salespersonId,
        Guid? departmentId, Guid? projectId, Guid? sourceQuotationId, string? remark, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("SALES_ORDER_CODE_REQUIRED", "Sales Order code is required.");
        }

        if (exchangeRate <= 0)
        {
            throw new DomainException("SALES_ORDER_EXCHANGE_RATE_INVALID", "Exchange rate must be greater than zero.");
        }

        if (deliveryDate < orderDate)
        {
            throw new DomainException("SALES_ORDER_DELIVERY_BEFORE_ORDER_DATE", "Delivery Date must be on or after the Order Date.");
        }

        var order = new SalesOrder(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), customerId, warehouseId, currencyId,
            priceListId, exchangeRate, orderDate, deliveryDate, salespersonId, departmentId, projectId,
            sourceQuotationId, remark?.Trim(), createdBy);

        return order;
    }

    public void AddLine(
        Guid productId, decimal quantity, decimal unitPrice, decimal discountPercentage, Guid? taxProfileId,
        Guid? lineWarehouseId, string? remark, Guid actorId)
    {
        EnsureEditable();

        if (_lines.Any(l => l.ProductId == productId))
        {
            throw new BusinessRuleViolationException("SALES_ORDER_PRODUCT_DUPLICATE", "Products cannot repeat on a Sales Order.");
        }

        _lines.Add(new SalesOrderLine(Id, productId, quantity, unitPrice, discountPercentage, taxProfileId, lineWarehouseId, remark));
        MarkUpdated(actorId);
    }

    /// <summary>Called by the Application layer once it has resolved the tax rate for a line via the
    /// Tax module's GetRateAsOf API (see SalesOrderLine.ApplyTax).</summary>
    public void ApplyLineTax(Guid lineId, decimal taxAmount, Guid actorId)
    {
        var line = _lines.FirstOrDefault(l => l.Id == lineId)
            ?? throw new EntityNotFoundException("SalesOrderLine", lineId);

        line.ApplyTax(taxAmount);
        MarkUpdated(actorId);
    }

    /// <summary>Set once, at creation time, after DiscountPolicyEvaluator has approved it against the
    /// ceilings in docs/metadata/document-types/sales-order.metadata.md's Discount Rules.</summary>
    public void SetDocumentDiscount(decimal discountPercentage, Guid actorId)
    {
        EnsureEditable();

        if (discountPercentage is < 0 or > 100)
        {
            throw new DomainException("SALES_ORDER_DOCUMENT_DISCOUNT_INVALID", "Document discount must be between 0 and 100.");
        }

        DocumentDiscountPercentage = Percentage.Create(discountPercentage);
        MarkUpdated(actorId);
    }

    /// <summary>Raises SalesOrderCreated here (rather than in Create()) because the use-case spec's
    /// workflow is Draft -> Validate -> Generate Number -> Calculate Amount -> Save -> Audit, i.e. the
    /// event should reflect the fully-lined, priced order, not an empty header.</summary>
    public void ConfirmCreated()
    {
        if (_lines.Count == 0)
        {
            throw new BusinessRuleViolationException("SALES_ORDER_NO_LINES", "A Sales Order requires at least one line.");
        }

        RaiseDomainEvent(new SalesOrderCreated(Id, TenantId, CompanyId, Code, CustomerId, TotalAmount));
    }

    public void Submit(Guid actorId)
    {
        EnsureEditable();

        if (_lines.Count == 0)
        {
            throw new BusinessRuleViolationException("SALES_ORDER_NO_LINES", "A Sales Order requires at least one line to be submitted.");
        }

        Status = SalesOrderStatus.PendingApproval;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SalesOrderSubmitted(Id));
    }

    /// <summary>
    /// Approve/Reject are called only by the Application layer's ApproveSalesOrderCommand/
    /// RejectSalesOrderCommand once the SalesOrderApproval aggregate (docs: Sales Order Approval
    /// feature) concludes its own multi-level/parallel decision process - this aggregate never decides
    /// approval itself, it only records the outcome (docs/specifications/workflows/ApprovalWorkflow.md:
    /// "Business modules... never implement approval state transitions themselves" - the "business
    /// module" making the decision here is SalesOrderApproval, a dedicated aggregate, not SalesOrder).
    /// There is no public API endpoint directly on SalesOrdersController for Approve/Reject - see
    /// SalesOrderApprovalsController.
    /// </summary>
    public void Approve(Guid actorId)
    {
        if (Status != SalesOrderStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("SALES_ORDER_INVALID_TRANSITION", "Only a Pending Approval order can be approved.");
        }

        Status = SalesOrderStatus.Approved;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SalesOrderApproved(Id, TotalAmount));
    }

    public void Reject(string reason, Guid actorId)
    {
        if (Status != SalesOrderStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException("SALES_ORDER_INVALID_TRANSITION", "Only a Pending Approval order can be rejected.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("SALES_ORDER_REJECT_REASON_REQUIRED", "A reason is required to reject a Sales Order.");
        }

        Status = SalesOrderStatus.Rejected;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SalesOrderRejected(Id, reason.Trim()));
    }

    /// <summary>"Re-approval after modification" - covers both the submitter withdrawing while still
    /// Pending Approval, and reopening a Rejected order for editing before a fresh submission. Both
    /// return the order to Draft so AddSalesOrderLineCommand (Draft-only) can be used again; the linked
    /// SalesOrderApproval.Resubmit() call happens in the Application layer's RecallSalesOrderCommand,
    /// not here (this aggregate has no reference to SalesOrderApproval).</summary>
    public void Recall(Guid actorId)
    {
        if (Status is not (SalesOrderStatus.PendingApproval or SalesOrderStatus.Rejected))
        {
            throw new BusinessRuleViolationException("SALES_ORDER_INVALID_TRANSITION", "Only a Pending Approval or Rejected order can be recalled to Draft.");
        }

        Status = SalesOrderStatus.Draft;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SalesOrderRecalled(Id));
    }

    /// <summary>"Draft Can Cancel, Approved Require Approval, Shipped Cannot Cancel"
    /// (sales-domain-knowledge.md's Cancellation Strategy). Shipment/Invoice states do not exist in
    /// this phase (no Inventory/Finance module yet), so cancellation is allowed from every non-terminal
    /// status; once ShipmentRequest/InvoiceRequest integration exists, this must be tightened to block
    /// cancellation once a shipment has been confirmed.</summary>
    public void Cancel(Guid actorId)
    {
        if (Status is SalesOrderStatus.Cancelled or SalesOrderStatus.Closed or SalesOrderStatus.Rejected)
        {
            throw new BusinessRuleViolationException("SALES_ORDER_INVALID_TRANSITION", "A Cancelled, Closed or Rejected order cannot be cancelled again.");
        }

        Status = SalesOrderStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new SalesOrderCancelled(Id));
    }

    /// <summary>"Wrong: Sales deletes completed order. Correct: Archive only."
    /// (sales-domain-knowledge.md's Common ERP Mistakes) - Close is the archival transition; there is
    /// no Delete/Remove operation on SalesOrder.</summary>
    public void Close(Guid actorId)
    {
        if (Status != SalesOrderStatus.Approved)
        {
            throw new BusinessRuleViolationException("SALES_ORDER_INVALID_TRANSITION", "Only an Approved order can be closed in this phase.");
        }

        Status = SalesOrderStatus.Closed;
        MarkDeleted(actorId);
        RaiseDomainEvent(new SalesOrderClosed(Id));
    }

    private void EnsureEditable()
    {
        if (Status != SalesOrderStatus.Draft)
        {
            throw new BusinessRuleViolationException("SALES_ORDER_NOT_EDITABLE", "Only a Draft Sales Order can be edited.");
        }
    }
}
