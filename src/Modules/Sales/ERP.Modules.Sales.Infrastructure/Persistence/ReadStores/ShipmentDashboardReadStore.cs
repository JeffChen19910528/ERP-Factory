using ERP.Modules.Sales.Application.Shipments.Queries.GetShipmentDashboard;
using Microsoft.EntityFrameworkCore;
using ShipmentStatus = global::ERP.Modules.Sales.Domain.Shipments.ShipmentStatus;

namespace ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;

public sealed class ShipmentDashboardReadStore(SalesDbContext dbContext) : IShipmentDashboardReadStore
{
    public async Task<ShipmentDashboardDto> GetAsync(Guid companyId, CancellationToken cancellationToken = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var query = dbContext.Shipments.AsNoTracking().Where(s => s.CompanyId == companyId);

        var pendingShipmentCount = await query.CountAsync(s => s.Status == ShipmentStatus.Draft, cancellationToken);
        var pickingTaskCount = await query.CountAsync(s => s.Status == ShipmentStatus.Picking, cancellationToken);
        var packingTaskCount = await query.CountAsync(s => s.Status == ShipmentStatus.Packing, cancellationToken);
        var todaysShipmentCount = await query.CountAsync(s => s.ShipDate == today, cancellationToken);
        var delayedShipmentCount = await query.CountAsync(
            s => s.Status != ShipmentStatus.Delivered && s.Status != ShipmentStatus.Cancelled
                 && s.EstimatedDeliveryDate != null && s.EstimatedDeliveryDate < today,
            cancellationToken);
        var deliveredOrderCount = await query.CountAsync(s => s.Status == ShipmentStatus.Delivered, cancellationToken);

        return new ShipmentDashboardDto(pendingShipmentCount, pickingTaskCount, packingTaskCount, todaysShipmentCount, delayedShipmentCount, deliveredOrderCount);
    }
}
