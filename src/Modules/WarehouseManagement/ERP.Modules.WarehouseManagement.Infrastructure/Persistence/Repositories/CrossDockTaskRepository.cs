using Microsoft.EntityFrameworkCore;
using CrossDockTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.CrossDockTask;
using ICrossDockTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.ICrossDockTaskRepository;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;

public sealed class CrossDockTaskRepository(WarehouseManagementDbContext dbContext) : EfRepository<CrossDockTaskAggregate, Guid>(dbContext), ICrossDockTaskRepository
{
    public async Task<CrossDockTaskAggregate?> GetByWarehouseTaskIdAsync(Guid warehouseTaskId, CancellationToken cancellationToken = default) =>
        await dbContext.CrossDockTasks.FirstOrDefaultAsync(t => t.WarehouseTaskId == warehouseTaskId, cancellationToken);

}
