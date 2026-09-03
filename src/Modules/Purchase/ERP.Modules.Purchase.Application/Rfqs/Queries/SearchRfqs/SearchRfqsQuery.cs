using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.Rfqs.Dtos;
using MediatR;

namespace ERP.Modules.Purchase.Application.Rfqs.Queries.SearchRfqs;

public sealed record SearchRfqsQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<RfqDto>>;

public interface IRfqSearchReadStore
{
    Task<PagedResult<RfqDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchRfqsQueryHandler(IRfqSearchReadStore readStore)
    : IRequestHandler<SearchRfqsQuery, PagedResult<RfqDto>>
{
    public Task<PagedResult<RfqDto>> Handle(SearchRfqsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, cancellationToken);
}
