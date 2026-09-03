namespace ERP.Modules.Customer.Domain.Customers;

/// <summary>
/// Commercial classification consumed by cross-module policy (rules/sales/discount.rule.md:
/// "CustomerType == VIP" / "Government Customer" exceptions; knowledge/decision-tree/
/// customer-credit-check.md: "Government Customer - Ignore Credit Limit", "Cash Customer - Ignore
/// Outstanding Balance", "Prepaid Customer - No Credit Check"). Customer only stores the
/// classification; Sales/Finance apply the actual policy (Sales requests, Finance decides).
/// </summary>
public enum CustomerCategory
{
    Standard = 1,
    Vip = 2,
    Government = 3,
    Distributor = 4,
    Internal = 5,
    Cash = 6,
    Prepaid = 7
}
