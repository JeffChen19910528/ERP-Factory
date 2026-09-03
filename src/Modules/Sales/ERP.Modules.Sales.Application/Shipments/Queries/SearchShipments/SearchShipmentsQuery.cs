using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.Shipments.Dtos;
using MediatR;

namespace ERP.Modules.Sales.Application.Shipments.Queries.SearchShipments;

public sealed record SearchShipmentsQuery(Guid CompanyId, PagedQueryParameters Parameters, string? Status) : IQuery<PagedResult<ShipmentDto>>;

public interface IShipmentSearchReadStore
{
    Task<PagedResult<ShipmentDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, string? status, CancellationToken cancellationToken = default);
}

public sealed class SearchShipmentsQueryHandler(IShipmentSearchReadStore readStore)
    : IRequestHandler<SearchShipmentsQuery, PagedResult<ShipmentDto>>
{
    public Task<PagedResult<ShipmentDto>> Handle(SearchShipmentsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.Status, cancellationToken);
}
