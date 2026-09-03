using Microsoft.EntityFrameworkCore;
using IShipmentRepository = global::ERP.Modules.Sales.Domain.Shipments.IShipmentRepository;
using ShipmentEntity = global::ERP.Modules.Sales.Domain.Shipments.Shipment;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Repositories;

public sealed class ShipmentRepository(SalesDbContext dbContext) : EfRepository<ShipmentEntity, Guid>(dbContext), IShipmentRepository
{
    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.Shipments.AnyAsync(s => s.CompanyId == companyId && s.Code == code, cancellationToken);

    public async Task<IReadOnlyList<ShipmentEntity>> GetBySalesOrderIdAsync(Guid salesOrderId, CancellationToken cancellationToken = default) =>
        await dbContext.Shipments.Where(s => s.SalesOrderId == salesOrderId).ToListAsync(cancellationToken);

}
