namespace ERP.Modules.Purchase.Domain.GoodsReceipts;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). Deliberately has no separate
/// Approved/Rejected pair the way PurchaseOrderStatus does - the Workflow module's positive outcome IS
/// physical receipt completion (Received); a negative outcome goes straight to Cancelled, since no
/// Revision capability exists for this feature (see
/// docs/specifications/usecases/purchase/GoodsReceipt.md's "Status Lifecycle" section).</summary>
public enum GoodsReceiptStatus
{
    Draft = 0,
    Submitted = 1,
    Received = 2,
    Cancelled = 3
}
