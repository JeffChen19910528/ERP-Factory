using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.Waves.Dtos;
using ERP.Modules.WarehouseManagement.Application.Waves.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IWaveRepository = global::ERP.Modules.WarehouseManagement.Domain.Waves.IWaveRepository;

namespace ERP.Modules.WarehouseManagement.Application.Waves.Queries.GetWaveHistory;

/// <summary>Wave History - one row per domain event this Wave has ever raised (Created/PriorityChanged/
/// Released/Completed/Cancelled), written eagerly by WaveHistoryEventHandler (Infrastructure) as each event
/// is published, ordered by OccurredAt - mirrors GetWarehouseTaskHistoryQuery exactly (Business Rule 9,
/// docs/specifications/usecases/warehouse/WavePicking.md).</summary>
public sealed record GetWaveHistoryQuery(Guid WaveId) : IQuery<IReadOnlyCollection<WaveHistoryEntryDto>>;

public interface IWaveHistoryReadStore
{
    Task<IReadOnlyCollection<WaveHistoryEntryDto>> GetHistoryAsync(Guid waveId, CancellationToken cancellationToken = default);
}

public sealed class GetWaveHistoryQueryHandler(IWaveRepository waveRepository, IWaveHistoryReadStore historyReadStore, ICurrentUserContext currentUser)
    : IRequestHandler<GetWaveHistoryQuery, IReadOnlyCollection<WaveHistoryEntryDto>>
{
    public async Task<IReadOnlyCollection<WaveHistoryEntryDto>> Handle(GetWaveHistoryQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var wave = await waveRepository.GetByIdAsync(request.WaveId, cancellationToken)
            ?? throw new EntityNotFoundException("Wave", request.WaveId);

        wave.EnsureBelongsToCompany(companyId);

        return await historyReadStore.GetHistoryAsync(request.WaveId, cancellationToken);
    }
}
