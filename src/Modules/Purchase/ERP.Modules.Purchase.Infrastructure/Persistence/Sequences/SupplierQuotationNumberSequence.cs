namespace ERP.Modules.Purchase.Infrastructure.Persistence.Sequences;

/// <summary>A technical, company-scoped counter backing ISupplierQuotationNumberGenerator - not a business
/// aggregate, mirrors RfqNumberSequence's own reasoning exactly (a separate sequence/table since RFQ and
/// Supplier Quotation are two different document series with two different code prefixes).</summary>
public sealed class SupplierQuotationNumberSequence
{
    public Guid CompanyId { get; private set; }

    public int LastNumber { get; private set; }

    private SupplierQuotationNumberSequence()
    {
    }

    public SupplierQuotationNumberSequence(Guid companyId)
    {
        CompanyId = companyId;
        LastNumber = 0;
    }

    public void Increment() => LastNumber++;
}
