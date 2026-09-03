using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.Waves.Dtos;
using ERP.Modules.WarehouseManagement.Application.Waves.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;

namespace ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveZonePickView;

/// <summary>
/// Zone Picking (Amendment, Business Rule 13, docs/specifications/usecases/warehouse/WavePicking.md) - groups
/// the same consolidated (ProductId, SuggestedBinId) rows GetWaveConsolidatedLinesQuery already computes by
/// the resolved Bin's own ZoneCode (existing same-module IBinRepository, reused unchanged), so a Wave's
/// picking work can be split across multiple Warehouse Staff, each assigned one Zone, working in parallel.
/// Rows whose SuggestedBinId is null (Manual-strategy Lines never resolve one) are grouped under an explicit
/// "Unassigned" zone bucket rather than dropped.
/// </summary>
public sealed record GetWaveZonePickViewQuery(Guid WaveId) : IQuery<IReadOnlyCollection<WaveZoneGroupDto>>;

public sealed class GetWaveZonePickViewQueryHandler(
    IWaveRepository waveRepository, IPickListRepository pickListRepository, IBinRepository binRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetWaveZonePickViewQuery, IReadOnlyCollection<WaveZoneGroupDto>>
{
    private const string UnassignedZone = "Unassigned";

    public async Task<IReadOnlyCollection<WaveZoneGroupDto>> Handle(GetWaveZonePickViewQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var wave = await waveRepository.GetByIdAsync(request.WaveId, cancellationToken)
            ?? throw new EntityNotFoundException("Wave", request.WaveId);

        wave.EnsureBelongsToCompany(companyId);

        var consolidatedLines = await WaveConsolidationBuilder.BuildAsync(wave, pickListRepository, cancellationToken);

        var zoneByBinId = new Dictionary<Guid, string>();
        var groups = new List<(string Zone, WaveConsolidatedLineDto Line)>();

        foreach (var line in consolidatedLines)
        {
            string zone;
            if (line.SuggestedBinId is null)
            {
                zone = UnassignedZone;
            }
            else if (!zoneByBinId.TryGetValue(line.SuggestedBinId.Value, out zone!))
            {
                var bin = await binRepository.GetByIdAsync(line.SuggestedBinId.Value, cancellationToken);
                zone = bin?.ZoneCode ?? UnassignedZone;
                zoneByBinId[line.SuggestedBinId.Value] = zone;
            }

            groups.Add((zone, line));
        }

        return groups
            .GroupBy(g => g.Zone)
            .Select(g => new WaveZoneGroupDto(g.Key, g.Select(x => x.Line).ToList()))
            .ToList();
    }
}
