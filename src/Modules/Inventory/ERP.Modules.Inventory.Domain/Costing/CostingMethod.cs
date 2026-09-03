namespace ERP.Modules.Inventory.Domain.Costing;

/// <summary>Never a boolean flag (docs/standards/database-standard.md).</summary>
public enum CostingMethod
{
    Fifo = 0,
    Average = 1,
    Standard = 2
}
