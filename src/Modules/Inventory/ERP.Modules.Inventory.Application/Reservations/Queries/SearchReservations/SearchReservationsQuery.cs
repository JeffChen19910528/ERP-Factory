using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Reservations.Dtos;
using MediatR;

namespace ERP.Modules.Inventory.Application.Reservations.Queries.SearchReservations;

public sealed record SearchReservationsQuery(Guid CompanyId, PagedQueryParameters Parameters, string? Status) : IQuery<PagedResult<InventoryReservationDto>>;

public interface IReservationSearchReadStore
{
    Task<PagedResult<InventoryReservationDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, string? status, CancellationToken cancellationToken = default);
}

public sealed class SearchReservationsQueryHandler(IReservationSearchReadStore readStore)
    : IRequestHandler<SearchReservationsQuery, PagedResult<InventoryReservationDto>>
{
    public Task<PagedResult<InventoryReservationDto>> Handle(SearchReservationsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.Status, cancellationToken);
}
