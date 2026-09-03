namespace ERP.Modules.Inventory.Infrastructure.Persistence.Sequences;

/// <summary>A technical, company-scoped counter backing ICycleCountNumberGenerator - not a business
/// aggregate, mirrors Purchase's own PurchaseReturnNumberSequence exactly ("CC-" series).</summary>
public sealed class CycleCountNumberSequence
{
    public Guid CompanyId { get; private set; }

    public int LastNumber { get; private set; }

    private CycleCountNumberSequence()
    {
    }

    public CycleCountNumberSequence(Guid companyId)
    {
        CompanyId = companyId;
        LastNumber = 0;
    }

    public void Increment() => LastNumber++;
}
