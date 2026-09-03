using ERP.Modules.WarehouseManagement.Application.Waves.Dtos;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;
using Wave = global::ERP.Modules.WarehouseManagement.Domain.Waves.Wave;

namespace ERP.Modules.WarehouseManagement.Application.Waves.Services;

/// <summary>
/// Picking Consolidation is a computed read, never stored state (Business Rule 5, docs/specifications/
/// usecases/warehouse/WavePicking.md). Extracted so GetWaveConsolidatedLinesQuery, GetWaveZonePickViewQuery,
/// and GetWaveRouteQuery (Amendment, Business Rules 13-14) share one implementation of "load every member
/// PickList's own Lines and group them by (ProductId, SuggestedBinId)" instead of three copies of the same
/// loop.
/// </summary>
internal static class WaveConsolidationBuilder
{
    public static async Task<IReadOnlyCollection<WaveConsolidatedLineDto>> BuildAsync(
        Wave wave, IPickListRepository pickListRepository, CancellationToken cancellationToken)
    {
        var contributions = new List<(Guid ProductId, Guid? SuggestedBinId, decimal RequestedQuantity, Guid ShipmentId, Guid PickListLineId)>();

        foreach (var member in wave.Lines)
        {
            var pickList = await pickListRepository.GetByIdAsync(member.PickListId, cancellationToken);
            if (pickList is null)
            {
                continue;
            }

            foreach (var line in pickList.Lines)
            {
                contributions.Add((line.ProductId, line.SuggestedBinId, line.RequestedQuantity, pickList.ShipmentId, line.Id));
            }
        }

        return contributions
            .GroupBy(c => (c.ProductId, c.SuggestedBinId))
            .Select(g => new WaveConsolidatedLineDto(
                g.Key.ProductId,
                g.Key.SuggestedBinId,
                g.Sum(c => c.RequestedQuantity),
                g.Select(c => c.ShipmentId).Distinct().ToList(),
                g.Select(c => c.PickListLineId).ToList()))
            .ToList();
    }
}
