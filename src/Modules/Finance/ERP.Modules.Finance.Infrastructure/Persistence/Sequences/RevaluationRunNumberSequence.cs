namespace ERP.Modules.Finance.Infrastructure.Persistence.Sequences;

/// <summary>
/// A technical, company-scoped counter backing IRevaluationRunNumberGenerator - not a business aggregate (no
/// audit columns/soft-delete; nothing a user directly views/edits), mirrors DepreciationRunNumberSequence
/// exactly.
/// </summary>
public sealed class RevaluationRunNumberSequence
{
    public Guid CompanyId { get; private set; }

    public int Year { get; private set; }

    public int LastNumber { get; private set; }

    private RevaluationRunNumberSequence()
    {
    }

    public RevaluationRunNumberSequence(Guid companyId, int year)
    {
        CompanyId = companyId;
        Year = year;
        LastNumber = 0;
    }

    public void Increment() => LastNumber++;
}
