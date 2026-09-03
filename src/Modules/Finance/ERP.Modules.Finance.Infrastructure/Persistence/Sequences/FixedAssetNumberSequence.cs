namespace ERP.Modules.Finance.Infrastructure.Persistence.Sequences;

/// <summary>
/// A technical, company-scoped counter backing IAssetNumberGenerator - not a business aggregate (no audit
/// columns/soft-delete; nothing a user directly views/edits), mirrors Purchase's own RfqNumberSequence
/// exactly. See IAssetNumberGenerator's own doc comment for why Fixed Asset generates its own AssetNumber
/// in-module instead of depending on a Document Number module.
/// </summary>
public sealed class FixedAssetNumberSequence
{
    public Guid CompanyId { get; private set; }

    public int Year { get; private set; }

    public int LastNumber { get; private set; }

    private FixedAssetNumberSequence()
    {
    }

    public FixedAssetNumberSequence(Guid companyId, int year)
    {
        CompanyId = companyId;
        Year = year;
        LastNumber = 0;
    }

    public void Increment() => LastNumber++;
}
