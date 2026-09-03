namespace ERP.Modules.Purchase.Infrastructure.Persistence.Sequences;

/// <summary>A technical, company-scoped counter backing IPurchaseReturnNumberGenerator - not a business
/// aggregate, mirrors every prior Purchase document's own sequence table exactly (a fifth document series,
/// "RET-").</summary>
public sealed class PurchaseReturnNumberSequence
{
    public Guid CompanyId { get; private set; }

    public int LastNumber { get; private set; }

    private PurchaseReturnNumberSequence()
    {
    }

    public PurchaseReturnNumberSequence(Guid companyId)
    {
        CompanyId = companyId;
        LastNumber = 0;
    }

    public void Increment() => LastNumber++;
}
