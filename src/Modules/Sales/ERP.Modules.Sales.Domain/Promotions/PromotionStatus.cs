namespace ERP.Modules.Sales.Domain.Promotions;

/// <summary>
/// Lifecycle: Draft -&gt; Active &lt;-&gt; Inactive -&gt; Expired/Archived. Mirrors CustomerPriceStatus's own
/// shape (the human-editable, audit-trailed record of "which campaign should exist") with two additions
/// this feature's spec explicitly asks for: Expired (the campaign period has explicitly been closed out,
/// distinct from merely Inactive/paused) and Archived only being reachable from Inactive or Expired.
/// </summary>
public enum PromotionStatus
{
    Draft = 1,
    Active = 2,
    Inactive = 3,
    Expired = 4,
    Archived = 5
}
