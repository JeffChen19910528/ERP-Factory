using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.Waves.Dtos;
using MediatR;
using WaveStatus = global::ERP.Modules.WarehouseManagement.Domain.Waves.WaveStatus;

namespace ERP.Modules.WarehouseManagement.Application.Waves.Queries.SearchWaves;

public sealed record SearchWavesQuery(Guid CompanyId, PagedQueryParameters Parameters, WaveStatus? Status) : IQuery<PagedResult<WaveDto>>;

public interface IWaveSearchReadStore
{
    Task<PagedResult<WaveDto>> SearchAsync(SearchWavesQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchWavesQueryHandler(IWaveSearchReadStore readStore) : IRequestHandler<SearchWavesQuery, PagedResult<WaveDto>>
{
    public Task<PagedResult<WaveDto>> Handle(SearchWavesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
