namespace ERP.Modules.Purchase.Infrastructure.Persistence.Sequences;

/// <summary>A technical, company-scoped counter backing IGoodsReceiptNumberGenerator - not a business
/// aggregate, mirrors every prior Purchase document's own sequence table exactly (a fourth document series,
/// "GR-", distinct from "RFQ-"/"SQ-"/"PO-").</summary>
public sealed class GoodsReceiptNumberSequence
{
    public Guid CompanyId { get; private set; }

    public int LastNumber { get; private set; }

    private GoodsReceiptNumberSequence()
    {
    }

    public GoodsReceiptNumberSequence(Guid companyId)
    {
        CompanyId = companyId;
        LastNumber = 0;
    }

    public void Increment() => LastNumber++;
}
