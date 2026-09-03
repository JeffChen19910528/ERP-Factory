namespace ERP.Modules.Purchase.Domain.PurchaseReturns;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). Unlike GoodsReceiptStatus (which
/// fuses Workflow approval and physical completion into one "Received" state), Approved and Returned are
/// deliberately separate here - approving a return is an authorization decision; physically executing it
/// (and posting the resulting Inventory Issue) is a distinct, later action. See
/// docs/specifications/usecases/purchase/PurchaseReturn.md's "Status Lifecycle" section.</summary>
public enum PurchaseReturnStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Returned = 3,
    Cancelled = 4
}
