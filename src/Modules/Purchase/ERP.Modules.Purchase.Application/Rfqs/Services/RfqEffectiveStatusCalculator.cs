using ERP.Modules.Purchase.Domain.Rfqs;

namespace ERP.Modules.Purchase.Application.Rfqs.Services;

/// <summary>
/// Read-side-only projection of the lazy Expired transition (Rfq.ApplyExpirationIfDue's own guard, mirrored
/// here without mutating anything - queries never modify state, CQRS rule). The stored Status column is only
/// ever corrected to Expired by a command handler calling ApplyExpirationIfDue before its own guard check;
/// this calculator lets GetById/Search report the same effective value on a read path in between.
/// </summary>
public static class RfqEffectiveStatusCalculator
{
    public static RfqStatus Compute(RfqStatus status, DateOnly expirationDate, DateOnly today) =>
        status == RfqStatus.Sent && expirationDate < today ? RfqStatus.Expired : status;
}
