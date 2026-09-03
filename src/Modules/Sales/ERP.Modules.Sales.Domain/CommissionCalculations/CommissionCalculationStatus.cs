namespace ERP.Modules.Sales.Domain.CommissionCalculations;

/// <summary>
/// A CommissionCalculation's own lifecycle, independent of the Sales Order it was computed from (the
/// order can move on to Shipment/Invoice/whatever comes next without affecting this record). Pending is
/// the automatically-created state (see SalesOrderClosedCommissionHandler); Approved is Commission's own
/// terminal "ready for Finance to pay" state per docs/specifications/usecases/sales/Commission.md -
/// actual payment posting is Finance's own scope (Phase 7, does not exist yet) and is represented here
/// only by Settled, a record-keeping marker Commission itself never automates. Rejected and Voided are
/// both non-payable end states: Rejected is a sales-manager decision made before approval (e.g. the
/// computation looks wrong), Voided is an administrative correction after the fact (e.g. the source
/// order was later cancelled/returned) - see CommissionCalculation.Void's own doc comment.
/// </summary>
public enum CommissionCalculationStatus
{
    Pending = 1,
    Approved = 2,
    Rejected = 3,
    Settled = 4,
    Voided = 5
}
