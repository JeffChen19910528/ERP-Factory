using ERP.Modules.Purchase.Domain.Rfqs;
using PurchaseRequestLineEntity = ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequestLine;

namespace ERP.Modules.Purchase.Application.Rfqs.Services;

/// <summary>
/// A pure derived computation (not a state-transition invariant, hence Application layer, not Domain -
/// mirrors DefaultCommissionResolver's own bracket-math living in Sales' Application layer): every distinct
/// (ProductId, WarehouseId) pair across the selected Purchase Requests' lines becomes one RfqLine, with
/// Quantity summed across all contributing lines for that pair.
/// </summary>
public static class RfqLineDerivation
{
    public static IReadOnlyCollection<RfqLineInput> Derive(IEnumerable<PurchaseRequestLineEntity> sourceLines) =>
        sourceLines
            .GroupBy(l => (l.ProductId, l.WarehouseId))
            .Select(g => new RfqLineInput(g.Key.ProductId, g.First().Description, g.Sum(l => l.Quantity), g.Key.WarehouseId))
            .ToArray();
}
