using ERP.Modules.Purchase.Domain.SupplierQuotations;

namespace ERP.Modules.Purchase.Application.SupplierQuotations.Services;

/// <summary>
/// Read-side-only projection of the lazy Expired transition (SupplierQuotation.ApplyExpirationIfDue's own
/// guard, mirrored here without mutating anything - queries never modify state, CQRS rule), exactly like
/// Rfq's own RfqEffectiveStatusCalculator.
/// </summary>
public static class SupplierQuotationEffectiveStatusCalculator
{
    public static SupplierQuotationStatus Compute(SupplierQuotationStatus status, DateOnly validUntil, DateOnly today) =>
        (status is SupplierQuotationStatus.Draft or SupplierQuotationStatus.Submitted or SupplierQuotationStatus.Accepted) && validUntil < today
            ? SupplierQuotationStatus.Expired
            : status;
}
