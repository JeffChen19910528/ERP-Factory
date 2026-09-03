namespace ERP.Modules.Finance.Infrastructure.Persistence.Sequences;

/// <summary>A technical, company-scoped counter backing ITaxSettlementNumberGenerator - not a business
/// aggregate, mirrors RevaluationRunNumberSequence exactly.</summary>
public sealed class TaxSettlementNumberSequence
{
    public Guid CompanyId { get; private set; }

    public int Year { get; private set; }

    public int LastNumber { get; private set; }

    private TaxSettlementNumberSequence()
    {
    }

    public TaxSettlementNumberSequence(Guid companyId, int year)
    {
        CompanyId = companyId;
        Year = year;
        LastNumber = 0;
    }

    public void Increment() => LastNumber++;
}
