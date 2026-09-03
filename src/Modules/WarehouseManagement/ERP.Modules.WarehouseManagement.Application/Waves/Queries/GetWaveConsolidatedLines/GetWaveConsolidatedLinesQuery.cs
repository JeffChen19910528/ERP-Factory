using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.Waves.Dtos;
using ERP.Modules.WarehouseManagement.Application.Waves.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;

namespace ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveConsolidatedLines;

/// <summary>
/// Picking Consolidation is a computed read, never stored state (Business Rule 5, docs/specifications/
/// usecases/warehouse/WavePicking.md). Loads every member PickList's own Lines (same-module
/// IPickListRepository, no HTTP hop) and groups them by (ProductId, SuggestedBinId), summing
/// RequestedQuantity across every contributing PickListLine - letting a picker see "pick this Product from
/// this Bin once, satisfying N Shipments" without any new persisted consolidation entity.
/// </summary>
public sealed record GetWaveConsolidatedLinesQuery(Guid WaveId) : IQuery<IReadOnlyCollection<WaveConsolidatedLineDto>>;

public sealed class GetWaveConsolidatedLinesQueryHandler(IWaveRepository waveRepository, IPickListRepository pickListRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetWaveConsolidatedLinesQuery, IReadOnlyCollection<WaveConsolidatedLineDto>>
{
    public async Task<IReadOnlyCollection<WaveConsolidatedLineDto>> Handle(GetWaveConsolidatedLinesQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var wave = await waveRepository.GetByIdAsync(request.WaveId, cancellationToken)
            ?? throw new EntityNotFoundException("Wave", request.WaveId);

        wave.EnsureBelongsToCompany(companyId);

        return await WaveConsolidationBuilder.BuildAsync(wave, pickListRepository, cancellationToken);
    }
}
