namespace ERP.Modules.Purchase.Infrastructure.Persistence.Sequences;

/// <summary>
/// A technical, company-scoped counter backing IRfqNumberGenerator - not a business aggregate (no audit
/// columns/soft-delete; nothing a user directly views/edits), so it deliberately does not derive from
/// AggregateRoot. See IRfqNumberGenerator's own doc comment for why RFQ generates its own Code in-module
/// instead of depending on a Document Number module.
/// </summary>
public sealed class RfqNumberSequence
{
    public Guid CompanyId { get; private set; }

    public int LastNumber { get; private set; }

    private RfqNumberSequence()
    {
    }

    public RfqNumberSequence(Guid companyId)
    {
        CompanyId = companyId;
        LastNumber = 0;
    }

    public void Increment() => LastNumber++;
}
