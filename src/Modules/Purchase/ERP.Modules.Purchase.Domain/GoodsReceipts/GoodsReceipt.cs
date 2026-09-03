using ERP.Modules.Purchase.Domain.GoodsReceipts.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Purchase.Domain.GoodsReceipts;

/// <summary>Create-time input for one Goods Receipt line. Cross-aggregate rules (SourcePurchaseOrderLineId
/// belongs to the referenced Purchase Order, Quantity within remaining bounds, Warehouse existence/Active
/// state) are validated in the Application layer, not here - aggregates never reference another aggregate
/// directly (Aggregate Rules). This type only carries already-decided values.</summary>
public sealed record GoodsReceiptLineInput(
    Guid SourcePurchaseOrderLineId, Guid ProductId, Guid WarehouseId, decimal Quantity, string? LotNumber,
    string? BatchNumber, IReadOnlyCollection<string>? SerialNumbers, string? Remark);

/// <summary>
/// Aggregate Root. Records the physical arrival of goods against an Approved Purchase Order, connecting
/// Purchase's paper commitment to Inventory's physical reality via IInventoryPostingService (Application
/// layer, one call per line - see docs/specifications/usecases/purchase/GoodsReceipt.md for the full
/// business-rule source). Mirrors PurchaseOrder's own shape (private ctor + Create() factory, one
/// DomainEvent per transition, lines populated once at Create) but has no Revision capability and no
/// separate Approved/Rejected pair - the Workflow module's positive outcome IS physical receipt completion
/// (Received).
/// </summary>
public sealed class GoodsReceipt : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<GoodsReceiptLine> _lines = [];

    public string Code { get; private set; } = null!;

    public Guid PurchaseOrderId { get; private set; }

    public Guid ReceiverId { get; private set; }

    public string ReceiverName { get; private set; } = null!;

    public DateOnly ReceiptDate { get; private set; }

    public GoodsReceiptInspectionStatus InspectionStatus { get; private set; }

    public string? Remark { get; private set; }

    public GoodsReceiptStatus Status { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public IReadOnlyCollection<GoodsReceiptLine> Lines => _lines.AsReadOnly();

    private GoodsReceipt()
    {
    }

    private GoodsReceipt(
        Guid id, Guid tenantId, Guid companyId, string code, Guid purchaseOrderId, Guid receiverId, string receiverName,
        DateOnly receiptDate, string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Code = code;
        PurchaseOrderId = purchaseOrderId;
        ReceiverId = receiverId;
        ReceiverName = receiverName;
        ReceiptDate = receiptDate;
        InspectionStatus = GoodsReceiptInspectionStatus.Pending;
        Remark = remark;
        Status = GoodsReceiptStatus.Draft;
        MarkCreated(createdBy);
    }

    public static GoodsReceipt Create(
        Guid tenantId, Guid companyId, string code, Guid purchaseOrderId, Guid receiverId, string receiverName,
        DateOnly receiptDate, string? remark, IReadOnlyCollection<GoodsReceiptLineInput> lines, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            throw new DomainException("GOODS_RECEIPT_CODE_REQUIRED", "Goods Receipt code is required.");
        }

        if (purchaseOrderId == Guid.Empty)
        {
            throw new DomainException("GOODS_RECEIPT_PURCHASE_ORDER_REQUIRED", "A source Purchase Order is required.");
        }

        if (receiverId == Guid.Empty)
        {
            throw new DomainException("GOODS_RECEIPT_RECEIVER_REQUIRED", "Receiver is required.");
        }

        if (string.IsNullOrWhiteSpace(receiverName))
        {
            throw new DomainException("GOODS_RECEIPT_RECEIVER_NAME_REQUIRED", "Receiver name is required.");
        }

        if (lines.Count == 0)
        {
            throw new BusinessRuleViolationException("GOODS_RECEIPT_NO_LINES", "A Goods Receipt requires at least one line.");
        }

        var receipt = new GoodsReceipt(
            Guid.NewGuid(), tenantId, companyId, code.Trim().ToUpperInvariant(), purchaseOrderId, receiverId,
            receiverName.Trim(), receiptDate, remark?.Trim(), createdBy);

        foreach (var line in lines)
        {
            receipt._lines.Add(new GoodsReceiptLine(
                receipt.Id, line.SourcePurchaseOrderLineId, line.ProductId, line.WarehouseId, line.Quantity,
                line.LotNumber, line.BatchNumber, line.SerialNumbers, line.Remark));
        }

        receipt.RaiseDomainEvent(new GoodsReceiptCreated(receipt.Id, tenantId, companyId, receipt.Code, purchaseOrderId));

        return receipt;
    }

    /// <summary>Available only while Draft - an inspection is a pre-Submit quality gate, not a post-Submit
    /// action (see the BA spec's "Inspection Status" section).</summary>
    public void RecordInspection(GoodsReceiptInspectionStatus inspectionStatus, Guid actorId)
    {
        EnsureDraft();

        InspectionStatus = inspectionStatus;
        MarkUpdated(actorId);
    }

    public void Submit(Guid actorId)
    {
        EnsureDraft();

        Status = GoodsReceiptStatus.Submitted;
        MarkUpdated(actorId);
        RaiseDomainEvent(new GoodsReceiptSubmitted(Id));
    }

    /// <summary>Called by the Application layer immediately after Submit() once the Workflow module has
    /// accepted the approval request.</summary>
    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != GoodsReceiptStatus.Submitted)
        {
            throw new BusinessRuleViolationException("GOODS_RECEIPT_INVALID_TRANSITION", "A workflow instance can only be attached to a Submitted Goods Receipt.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
    }

    /// <summary>Never invoked directly from the API - applied only by GoodsReceiptWorkflowOutcomeHandler,
    /// and only after every line has already been successfully posted to Inventory (Application layer
    /// orchestration - this aggregate has no knowledge of Inventory at all).</summary>
    public void MarkReceived(Guid actorId)
    {
        if (Status != GoodsReceiptStatus.Submitted)
        {
            throw new BusinessRuleViolationException("GOODS_RECEIPT_INVALID_TRANSITION", "Only a Submitted Goods Receipt can be marked Received.");
        }

        Status = GoodsReceiptStatus.Received;
        MarkUpdated(actorId);
        RaiseDomainEvent(new GoodsReceiptReceived(Id, TenantId, ReceiverName));
    }

    /// <summary>Available from Draft or Submitted only - never once Received, since stock has already been
    /// posted to Inventory at that point (a future Purchase Return concern, out of scope here).</summary>
    public void Cancel(Guid actorId)
    {
        if (Status is not (GoodsReceiptStatus.Draft or GoodsReceiptStatus.Submitted))
        {
            throw new BusinessRuleViolationException("GOODS_RECEIPT_INVALID_TRANSITION", "Only a Draft or Submitted Goods Receipt can be cancelled.");
        }

        Status = GoodsReceiptStatus.Cancelled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new GoodsReceiptCancelled(Id, TenantId, ReceiverName));
    }

    private void EnsureDraft()
    {
        if (Status != GoodsReceiptStatus.Draft)
        {
            throw new BusinessRuleViolationException("GOODS_RECEIPT_NOT_EDITABLE", "Only a Draft Goods Receipt can be edited.");
        }
    }
}
