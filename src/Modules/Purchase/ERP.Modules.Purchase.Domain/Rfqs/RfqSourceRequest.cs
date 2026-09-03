using ERP.SharedKernel.Domain;

namespace ERP.Modules.Purchase.Domain.Rfqs;

/// <summary>
/// Owned link record - one row per Approved Purchase Request this Rfq was sourced from. A plain Guid
/// reference, no navigation property: PurchaseRequest is a different aggregate root and aggregates never
/// reference each other directly (Aggregate Rules). Populated only at Create time (or Revision replay).
/// </summary>
public sealed class RfqSourceRequest : Entity<Guid>
{
    public Guid RfqId { get; private set; }

    public Guid PurchaseRequestId { get; private set; }

    private RfqSourceRequest()
    {
    }

    internal RfqSourceRequest(Guid rfqId, Guid purchaseRequestId)
        : base(Guid.NewGuid())
    {
        RfqId = rfqId;
        PurchaseRequestId = purchaseRequestId;
    }
}
