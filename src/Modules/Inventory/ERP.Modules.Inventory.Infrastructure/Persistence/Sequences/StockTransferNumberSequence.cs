namespace ERP.Modules.Inventory.Infrastructure.Persistence.Sequences;

/// <summary>A technical, company-scoped counter backing IStockTransferNumberGenerator - not a business
/// aggregate, mirrors StockAdjustmentNumberSequence/CycleCountNumberSequence exactly ("TRF-" series).</summary>
public sealed class StockTransferNumberSequence
{
    public Guid CompanyId { get; private set; }

    public int LastNumber { get; private set; }

    private StockTransferNumberSequence()
    {
    }

    public StockTransferNumberSequence(Guid companyId)
    {
        CompanyId = companyId;
        LastNumber = 0;
    }

    public void Increment() => LastNumber++;
}
