namespace ERP.Modules.Inventory.Infrastructure.Persistence.Sequences;

/// <summary>A technical, company-scoped counter backing IStockAdjustmentNumberGenerator - not a business
/// aggregate, mirrors CycleCountNumberSequence/PurchaseReturnNumberSequence exactly ("ADJ-" series).</summary>
public sealed class StockAdjustmentNumberSequence
{
    public Guid CompanyId { get; private set; }

    public int LastNumber { get; private set; }

    private StockAdjustmentNumberSequence()
    {
    }

    public StockAdjustmentNumberSequence(Guid companyId)
    {
        CompanyId = companyId;
        LastNumber = 0;
    }

    public void Increment() => LastNumber++;
}
