using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;
using WarehouseTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTask;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Repositories;

public sealed class WarehouseTaskRepository(WarehouseManagementDbContext dbContext) : EfRepository<WarehouseTaskAggregate, Guid>(dbContext), IWarehouseTaskRepository
{
}
