using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.ShipmentRequests.Dtos;
using MediatR;

namespace ERP.Modules.Sales.Application.ShipmentRequests.Queries.SearchShipmentRequests;

public sealed record SearchShipmentRequestsQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<ShipmentRequestDto>>;

public interface IShipmentRequestSearchReadStore
{
    Task<PagedResult<ShipmentRequestDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchShipmentRequestsQueryHandler(IShipmentRequestSearchReadStore readStore)
    : IRequestHandler<SearchShipmentRequestsQuery, PagedResult<ShipmentRequestDto>>
{
    public Task<PagedResult<ShipmentRequestDto>> Handle(SearchShipmentRequestsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, cancellationToken);
}
