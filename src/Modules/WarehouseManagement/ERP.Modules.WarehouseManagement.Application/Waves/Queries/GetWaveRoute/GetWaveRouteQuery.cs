using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.Waves.Dtos;
using ERP.Modules.WarehouseManagement.Application.Waves.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using Bin = global::ERP.Modules.WarehouseManagement.Domain.Bins.Bin;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;

namespace ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveRoute;

/// <summary>
/// Route Optimization (Amendment, Business Rule 14, docs/specifications/usecases/warehouse/WavePicking.md) -
/// orders the same consolidated rows GetWaveConsolidatedLinesQuery already computes into a suggested pick
/// sequence by each resolved Bin's own ZoneCode/AisleCode/RackCode/ShelfCode path (ascending, lexicographic,
/// ordinal since Bin.Create already trims/upper-cases these codes) - a documented proxy for real
/// travel-distance optimization, since this platform has no physical coordinate/layout model. Rows with no
/// resolved SuggestedBinId (Manual strategy) sort last, grouped together, in their original order.
/// </summary>
public sealed record GetWaveRouteQuery(Guid WaveId) : IQuery<IReadOnlyCollection<WaveRouteLineDto>>;

public sealed class GetWaveRouteQueryHandler(
    IWaveRepository waveRepository, IPickListRepository pickListRepository, IBinRepository binRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetWaveRouteQuery, IReadOnlyCollection<WaveRouteLineDto>>
{
    public async Task<IReadOnlyCollection<WaveRouteLineDto>> Handle(GetWaveRouteQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var wave = await waveRepository.GetByIdAsync(request.WaveId, cancellationToken)
            ?? throw new EntityNotFoundException("Wave", request.WaveId);

        wave.EnsureBelongsToCompany(companyId);

        var consolidatedLines = await WaveConsolidationBuilder.BuildAsync(wave, pickListRepository, cancellationToken);

        var binById = new Dictionary<Guid, Bin?>();
        var routeLines = new List<WaveRouteLineDto>();

        foreach (var line in consolidatedLines)
        {
            Bin? bin = null;
            if (line.SuggestedBinId is not null)
            {
                if (!binById.TryGetValue(line.SuggestedBinId.Value, out bin))
                {
                    bin = await binRepository.GetByIdAsync(line.SuggestedBinId.Value, cancellationToken);
                    binById[line.SuggestedBinId.Value] = bin;
                }
            }

            routeLines.Add(new WaveRouteLineDto(line, bin?.Code, bin?.ZoneCode, bin?.AisleCode, bin?.RackCode, bin?.ShelfCode));
        }

        return routeLines
            .Select((routeLine, index) => (RouteLine: routeLine, OriginalIndex: index))
            .OrderBy(x => x.RouteLine.ZoneCode is null ? 1 : 0)
            .ThenBy(x => x.RouteLine.ZoneCode, StringComparer.Ordinal)
            .ThenBy(x => x.RouteLine.AisleCode, StringComparer.Ordinal)
            .ThenBy(x => x.RouteLine.RackCode, StringComparer.Ordinal)
            .ThenBy(x => x.RouteLine.ShelfCode, StringComparer.Ordinal)
            .ThenBy(x => x.OriginalIndex)
            .Select(x => x.RouteLine)
            .ToList();
    }
}
