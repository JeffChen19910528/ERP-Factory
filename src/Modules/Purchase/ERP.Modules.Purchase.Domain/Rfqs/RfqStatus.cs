namespace ERP.Modules.Purchase.Domain.Rfqs;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). Expired is a lazily-applied
/// terminal state (see Rfq.ApplyExpirationIfDue) rather than a background-computed one - see
/// docs/specifications/usecases/purchase/RFQ.md's "RFQ Status Lifecycle" section.</summary>
public enum RfqStatus
{
    Draft = 0,
    Sent = 1,
    Closed = 2,
    Expired = 3,
    Cancelled = 4
}
