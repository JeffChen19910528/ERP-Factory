using Microsoft.EntityFrameworkCore;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;
using PickListAggregate = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickList;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;

public sealed class PickListRepository(WarehouseManagementDbContext dbContext) : EfRepository<PickListAggregate, Guid>(dbContext), IPickListRepository
{
    public async override Task<PickListAggregate?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.PickLists.Include(p => p.Lines).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<PickListAggregate?> GetByShipmentIdAsync(Guid shipmentId, CancellationToken cancellationToken = default) =>
        await dbContext.PickLists.Include(p => p.Lines).FirstOrDefaultAsync(p => p.ShipmentId == shipmentId, cancellationToken);

    public async Task<PickListAggregate?> GetByLineIdAsync(Guid lineId, CancellationToken cancellationToken = default) =>
        await dbContext.PickLists.Include(p => p.Lines).FirstOrDefaultAsync(p => p.Lines.Any(l => l.Id == lineId), cancellationToken);

    public async Task<IReadOnlyCollection<PickListAggregate>> GetPendingByWarehouseIdAsync(
        Guid companyId, Guid warehouseId, CancellationToken cancellationToken = default) =>
        await dbContext.PickLists
            .Include(p => p.Lines)
            .Where(p => p.CompanyId == companyId && p.WarehouseId == warehouseId && p.Status == Domain.Picking.PickListStatus.Pending)
            .ToListAsync(cancellationToken);

}
