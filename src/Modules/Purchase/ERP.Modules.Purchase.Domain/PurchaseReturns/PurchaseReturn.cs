using ERP.Modules.Purchase.Domain.PurchaseReturns.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Purchase.Domain.PurchaseReturns;

/// <summary>Create-time input for one Purchase Return line. Cross-aggregate rules (SourceGoodsReceiptLineId
/// belongs to the referenced Goods Receipt, Quantity within remaining returnable bounds) are validated in
/// the Application layer, not here - aggregates never reference another aggregate directly.</summary>
public sealed record PurchaseReturnLineInput(
    Guid SourceGoodsReceiptLineId, Guid ProductId, Guid WarehouseId, decimal Quantity, string? LotNumber,
    string? BatchNumber, string? Remark);

/// <summary>
/// Aggregate Root. Records goods sent back to a Supplier after having already been received - the closing
/// transaction of Phase 4's transactional core (Purchase Request -> RFQ -> Supplier Quotation -> Purchase
/// Order -> Goods Receipt -> Purchase Return). See
/// docs/specifications/usecases/purchase/PurchaseReturn.md for the full business-rule source. Mirrors
/// GoodsReceipt's own shape (private ctor + Create() factory, one DomainEvent per transition, lines
/// populated once at Create) but deliberately separates Workflow approval (Approve()) from physical
/// execution (MarkReturned(), called only by a distinct Complete command, never automatically from the
/// Workflow outcome) - the one structural difference from every prior Purchase workflow-outcome shape.
/// </summary>
public sealed class PurchaseReturn : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<PurchaseReturnLine> _lines = [];

    public string Code { get; private set; } = null!;

    public Guid GoodsReceiptId { get; private set; }

    public Guid PurchaseOrderId { get; private set; }

    public Guid SupplierId { get; private set; }

    public string ReturnReason { get; private set; } = null!;

    public DateOnly ReturnDate { get; private set; }

    public string? Remark { get; private set; }

    public PurchaseReturnStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public IReadOnlyCollection<PurchaseReturnLine> Lines => _lines.AsReadOnly();

    private PurchaseReturn()
    {
    }

    private PurchaseReturn(
        Guid id, Guid tenantId, Guid companyId, string code, Guid goodsReceiptId, Guid purchaseOrderId, Guid supplierId,
        string returnReason, DateOnly returnDate, string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        GoodsReceiptId = goodsReceiptId;
        PurchaseOrderId = purchaseOrderId;
        SupplierId = supplierId;
        ReturnReason = returnReason;
        ReturnDate = returnDate;
        Remark = remark;
        Status = PurchaseReturnStatus.Draft;
        MarkCreated(createdBy);
    }

    public static PurchaseReturn Create(
        Guid tenantId, Guid companyId, string code, Guid goodsReceiptId, Guid purchaseOrderId, Guid supplierId,
        string returnReason, DateOnly returnDate, string? remark, IReadOnlyCollection<PurchaseReturnLineInput> lines,
        Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("PURCHASE_RETURN_CODE_REQUIRED", "Purchase Return code is required.");
        }

        if (goodsReceiptId == Guid.Empty)
        {
            throw new DomainException("PURCHASE_RETURN_SOURCE_RECEIPT_REQUIRED", "A source Goods Receipt is required.");
        }

        if (string.IsNullOrWhiteSpace(returnReason))
        {
            throw new DomainException("PURCHASE_RETURN_REASON_REQUIRED", "A Return Reason is required.");
        }

        if (lines.Count == 0)
        {
            throw new BusinessRuleViolationException("PURCHASE_RETURN_NO_LINES", "A Purchase Return requires at least one line.");
        }

        var purchaseReturn = new PurchaseReturn(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), goodsReceiptId, purchaseOrderId,
            supplierId, returnReason.Trim(), returnDate, remark?.Trim(), createdBy);

        foreach (var line in lines)
        {
            purchaseReturn._lines.Add(new PurchaseReturnLine(
                purchaseReturn.Id, line.SourceGoodsReceiptLineId, line.ProductId, line.WarehouseId, line.Quantity,
                line.LotNumber, line.BatchNumber, line.Remark));
        }

        purchaseReturn.RaiseDomainEvent(new PurchaseReturnCreated(purchaseReturn.Id, tenantId, companyId, purchaseReturn.Code, goodsReceiptId));

        return purchaseReturn;
    }

    public void Submit(Guid actorId)
    {
        EnsureDraft();

        Status = PurchaseReturnStatus.Submitted;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PurchaseReturnSubmitted(Id));
    }

    /// <summary>Called by the Application layer immediately after Submit() once the Workflow module has
    /// accepted the approval request.</summary>
    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != PurchaseReturnStatus.Submitted)
        {
            throw new BusinessRuleViolationException("PURCHASE_RETURN_INVALID_TRANSITION", "A workflow instance can only be attached to a Submitted Purchase Return.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
    }

    /// <summary>Never invoked directly from the API - applied only by PurchaseReturnWorkflowOutcomeHandler
    /// on a final Approved outcome. Unlike GoodsReceipt.MarkReceived, this never touches Inventory - it is
    /// purely the authorization decision. Physical execution is a distinct, later action
    /// (CompletePurchaseReturnCommand -> MarkReturned).</summary>
    public void Approve(Guid actorId)
    {
        if (Status != PurchaseReturnStatus.Submitted)
        {
            throw new BusinessRuleViolationException("PURCHASE_RETURN_INVALID_TRANSITION", "Only a Submitted Purchase Return can be approved.");
        }

        Status = PurchaseReturnStatus.Approved;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PurchaseReturnApproved(Id));
    }

    /// <summary>Called only by CompletePurchaseReturnCommandHandler, and only after every line has already
    /// been successfully posted to Inventory as an Issue (Application layer orchestration - this aggregate
    /// has no knowledge of Inventory at all).</summary>
    public void MarkReturned(Guid actorId)
    {
        if (Status != PurchaseReturnStatus.Approved)
        {
            throw new BusinessRuleViolationException("PURCHASE_RETURN_INVALID_TRANSITION", "Only an Approved Purchase Return can be marked Returned.");
        }

        Status = PurchaseReturnStatus.Returned;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PurchaseReturnReturned(Id, TenantId, SupplierId));
    }

    /// <summary>Available from Draft, Submitted, or Approved - never once Returned, since stock has
    /// already been decreased at that point (mirrors PurchaseOrder's own Cancel-through-Approved
    /// reasoning).</summary>
    public void Cancel(Guid actorId)
    {
        if (Status is not (PurchaseReturnStatus.Draft or PurchaseReturnStatus.Submitted or PurchaseReturnStatus.Approved))
        {
            throw new BusinessRuleViolationException("PURCHASE_RETURN_INVALID_TRANSITION", "Only a Draft, Submitted, or Approved Purchase Return can be cancelled.");
        }

        Status = PurchaseReturnStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new PurchaseReturnCancelled(Id, TenantId));
    }

    private void EnsureDraft()
    {
        if (Status != PurchaseReturnStatus.Draft)
        {
            throw new BusinessRuleViolationException("PURCHASE_RETURN_NOT_EDITABLE", "Only a Draft Purchase Return can be edited.");
        }
    }
}
