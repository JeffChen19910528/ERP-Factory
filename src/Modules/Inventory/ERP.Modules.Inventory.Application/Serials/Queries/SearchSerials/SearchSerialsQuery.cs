using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Serials.Dtos;
using MediatR;

namespace ERP.Modules.Inventory.Application.Serials.Queries.SearchSerials;

public sealed record SearchSerialsQuery(Guid CompanyId, PagedQueryParameters Parameters, Guid? ProductId, string? Status) : IQuery<PagedResult<SerialDto>>;

public interface ISerialSearchReadStore
{
    Task<PagedResult<SerialDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? productId, string? status, CancellationToken cancellationToken = default);
}

public sealed class SearchSerialsQueryHandler(ISerialSearchReadStore readStore) : IRequestHandler<SearchSerialsQuery, PagedResult<SerialDto>>
{
    public Task<PagedResult<SerialDto>> Handle(SearchSerialsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.ProductId, request.Status, cancellationToken);
}
