using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.PurchaseRequests.Dtos;
using MediatR;

namespace ERP.Modules.Purchase.Application.PurchaseRequests.Queries.SearchPurchaseRequests;

public sealed record SearchPurchaseRequestsQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<PurchaseRequestDto>>;

public interface IPurchaseRequestSearchReadStore
{
    Task<PagedResult<PurchaseRequestDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchPurchaseRequestsQueryHandler(IPurchaseRequestSearchReadStore readStore)
    : IRequestHandler<SearchPurchaseRequestsQuery, PagedResult<PurchaseRequestDto>>
{
    public Task<PagedResult<PurchaseRequestDto>> Handle(SearchPurchaseRequestsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, cancellationToken);
}
