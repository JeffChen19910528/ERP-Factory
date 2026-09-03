namespace ERP.Modules.Sales.Domain.SalesReturns;

/// <summary>
/// "Return never modifies shipment directly. Return generates Return Request -> Inspection ->
/// Inventory Return -> Credit Note -> Accounting" (docs/knowledge/sales/sales-domain-knowledge.md).
/// Inspection/Inventory Return/Credit Note/Accounting all belong to Inventory and Finance (modules
/// that do not exist yet) - Sales only owns the Return Request lifecycle up to Approved.
/// </summary>
public enum SalesReturnStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}
