namespace ERP.Modules.Purchase.Domain.PurchaseRequests;

/// <summary>Never a boolean/string (docs/standards/database-standard.md, CLAUDE.md's "Avoid hardcoded strings").</summary>
public enum PurchaseRequestPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Urgent = 3
}
