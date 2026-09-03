using ERP.BuildingBlocks.Application.Queries;
using MediatR;

namespace ERP.Modules.Sales.Application.Shipments.Queries.GetShipmentDashboard;

/// <summary>Backs the Dashboard requirement: Pending Shipment, Picking Tasks, Packing Tasks, Today's
/// Shipments, Delayed Shipments, Delivered Orders.</summary>
public sealed record GetShipmentDashboardQuery(Guid CompanyId) : IQuery<ShipmentDashboardDto>;

public sealed record ShipmentDashboardDto(
    int PendingShipmentCount,
    int PickingTaskCount,
    int PackingTaskCount,
    int TodaysShipmentCount,
    int DelayedShipmentCount,
    int DeliveredOrderCount);

public interface IShipmentDashboardReadStore
{
    Task<ShipmentDashboardDto> GetAsync(Guid companyId, CancellationToken cancellationToken = default);
}

public sealed class GetShipmentDashboardQueryHandler(IShipmentDashboardReadStore readStore)
    : IRequestHandler<GetShipmentDashboardQuery, ShipmentDashboardDto>
{
    public Task<ShipmentDashboardDto> Handle(GetShipmentDashboardQuery request, CancellationToken cancellationToken) =>
        readStore.GetAsync(request.CompanyId, cancellationToken);
}
