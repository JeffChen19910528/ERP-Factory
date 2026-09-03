namespace ERP.Modules.Finance.Domain.TaxPosting;

/// <summary>
/// Whether a <see cref="TaxPosting"/> recognizes tax the company can reclaim (Input, from a Supplier
/// Invoice/AP) or tax the company owes (Output, from a Customer Invoice/AR). The Tax master-data module's own
/// <c>TaxType</c> (Vat/Gst/SalesTax/...) never encodes direction - direction is derived by Tax Posting from the
/// calling source document, never from Tax master data itself.
/// </summary>
public enum TaxDirection
{
    Input = 0,
    Output = 1
}

/// <summary>Draft (calculated, not yet posted) -> Posted / Skipped (exempt or zero-rate - Business Rule:
/// Tax Exemption never fabricates a posting); Posted -> Reversed. Mirrors RevaluationRunStatus's own
/// Draft/Posted/Reversed shape.</summary>
public enum TaxPostingStatus
{
    Draft = 0,
    Posted = 1,
    Skipped = 2,
    Reversed = 3
}

/// <summary>Draft (aggregated, not yet posted) -> Settled; Settled -> Reversed.</summary>
public enum TaxSettlementStatus
{
    Draft = 0,
    Settled = 1,
    Reversed = 2
}
