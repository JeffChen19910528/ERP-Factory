using ERP.BuildingBlocks.Application.Queries;
using MediatR;

namespace ERP.Modules.Inventory.Application.Stock.Queries.GetInventoryDashboard;

/// <summary>Backs the Dashboard requirement: Reserved Stock, Available Stock, Expired Reservations,
/// Reservation Utilization, Warehouse Reservation Statistics.</summary>
public sealed record GetInventoryDashboardQuery(Guid CompanyId) : IQuery<InventoryDashboardDto>;

public sealed record WarehouseReservationStatDto(Guid WarehouseId, int ActiveReservationCount, decimal ReservedQuantity);

public sealed record InventoryDashboardDto(
    decimal TotalOnHandQuantity,
    decimal TotalReservedQuantity,
    decimal TotalAvailableQuantity,
    int ActiveReservationCount,
    int PartiallyReservedCount,
    int ExpiredReservationCount,
    double ReservationUtilizationPercentage,
    IReadOnlyCollection<WarehouseReservationStatDto> WarehouseStatistics);

public interface IInventoryDashboardReadStore
{
    Task<InventoryDashboardDto> GetAsync(Guid companyId, CancellationToken cancellationToken = default);
}

public sealed class GetInventoryDashboardQueryHandler(IInventoryDashboardReadStore readStore)
    : IRequestHandler<GetInventoryDashboardQuery, InventoryDashboardDto>
{
    public Task<InventoryDashboardDto> Handle(GetInventoryDashboardQuery request, CancellationToken cancellationToken) =>
        readStore.GetAsync(request.CompanyId, cancellationToken);
}
