using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.Bins.Dtos;
using MediatR;
using BinStatus = global::ERP.Modules.WarehouseManagement.Domain.Bins.BinStatus;
using BinType = global::ERP.Modules.WarehouseManagement.Domain.Bins.BinType;

namespace ERP.Modules.WarehouseManagement.Application.Bins.Queries.SearchBins;

public sealed record SearchBinsQuery(
    Guid CompanyId,
    PagedQueryParameters Parameters,
    Guid? WarehouseId,
    string? ZoneCode,
    string? AisleCode,
    string? RackCode,
    string? ShelfCode,
    BinType? BinType,
    BinStatus? Status) : IQuery<PagedResult<BinDto>>;

public interface IBinSearchReadStore
{
    Task<PagedResult<BinDto>> SearchAsync(SearchBinsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchBinsQueryHandler(IBinSearchReadStore readStore) : IRequestHandler<SearchBinsQuery, PagedResult<BinDto>>
{
    public Task<PagedResult<BinDto>> Handle(SearchBinsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
