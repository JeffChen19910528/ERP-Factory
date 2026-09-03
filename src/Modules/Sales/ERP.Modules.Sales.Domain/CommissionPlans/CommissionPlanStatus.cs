namespace ERP.Modules.Sales.Domain.CommissionPlans;

/// <summary>
/// Lifecycle: Draft -&gt; Active &lt;-&gt; Inactive -&gt; Expired/Archived - mirrors PromotionStatus exactly
/// (see docs/specifications/usecases/sales/Commission.md and Promotion.cs's own doc comment for why
/// Sales never rebuilds Rule Engine's own versioning/priority semantics).
/// </summary>
public enum CommissionPlanStatus
{
    Draft = 1,
    Active = 2,
    Inactive = 3,
    Expired = 4,
    Archived = 5
}
