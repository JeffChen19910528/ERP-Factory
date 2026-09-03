using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Batches.Dtos;
using MediatR;

namespace ERP.Modules.Inventory.Application.Batches.Queries.SearchBatches;

public sealed record SearchBatchesQuery(Guid CompanyId, PagedQueryParameters Parameters, Guid? ProductId, string? Status) : IQuery<PagedResult<BatchDto>>;

public interface IBatchSearchReadStore
{
    Task<PagedResult<BatchDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? productId, string? status, CancellationToken cancellationToken = default);
}

public sealed class SearchBatchesQueryHandler(IBatchSearchReadStore readStore) : IRequestHandler<SearchBatchesQuery, PagedResult<BatchDto>>
{
    public Task<PagedResult<BatchDto>> Handle(SearchBatchesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.ProductId, request.Status, cancellationToken);
}
