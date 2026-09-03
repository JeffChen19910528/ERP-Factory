namespace ERP.Modules.Sales.Domain.CustomerPrices;

/// <summary>
/// Lifecycle mirrors PriceList/TaxProfile's own shape (Draft -> Active &lt;-&gt; Inactive -> Archived) -
/// the human-editable, audit-trailed record of "which override should exist" for a Customer/Product
/// pair. The runtime decision of whether it actually applies at order time is delegated to Rule Engine
/// (see CustomerPrice.cs's own doc comment and Sales/README.md's Customer Pricing section).
/// </summary>
public enum CustomerPriceStatus
{
    Draft = 1,
    Active = 2,
    Inactive = 3,
    Archived = 4
}
