using Microsoft.EntityFrameworkCore;
using IPutAwayTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.PutAway.IPutAwayTaskRepository;
using PutAwayTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.PutAway.PutAwayTask;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;

public sealed class PutAwayTaskRepository(WarehouseManagementDbContext dbContext) : EfRepository<PutAwayTaskAggregate, Guid>(dbContext), IPutAwayTaskRepository
{
    public async Task<PutAwayTaskAggregate?> GetByWarehouseTaskIdAsync(Guid warehouseTaskId, CancellationToken cancellationToken = default) =>
        await dbContext.PutAwayTasks.FirstOrDefaultAsync(t => t.WarehouseTaskId == warehouseTaskId, cancellationToken);

}
