namespace ERP.Modules.Purchase.Infrastructure.Persistence.Sequences;

/// <summary>A technical, company-scoped counter backing IPurchaseOrderNumberGenerator - not a business
/// aggregate, mirrors RfqNumberSequence's/SupplierQuotationNumberSequence's own reasoning exactly (a separate
/// sequence/table since Purchase Order is a third document series with its own code prefix).</summary>
public sealed class PurchaseOrderNumberSequence
{
    public Guid CompanyId { get; private set; }

    public int LastNumber { get; private set; }

    private PurchaseOrderNumberSequence()
    {
    }

    public PurchaseOrderNumberSequence(Guid companyId)
    {
        CompanyId = companyId;
        LastNumber = 0;
    }

    public void Increment() => LastNumber++;
}
