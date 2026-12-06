using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;
using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;
using BinEntity = global::ERP.Modules.WarehouseManagement.Domain.Bins.Bin;
using CrossDockTaskEntity = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.CrossDockTask;
using PickListEntity = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickList;
using PutAwayTaskEntity = global::ERP.Modules.WarehouseManagement.Domain.PutAway.PutAwayTask;
using WarehouseTaskEntity = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTask;
using WaveEntity = global::ERP.Modules.WarehouseManagement.Domain.Waves.Wave;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence;

public sealed class WarehouseManagementDbContext(DbContextOptions<WarehouseManagementDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<BinEntity> Bins => Set<BinEntity>();

    public DbSet<WarehouseTaskEntity> WarehouseTasks => Set<WarehouseTaskEntity>();

    public DbSet<WarehouseTaskHistoryEntry> WarehouseTaskHistoryEntries => Set<WarehouseTaskHistoryEntry>();

    public DbSet<PutAwayTaskEntity> PutAwayTasks => Set<PutAwayTaskEntity>();

    public DbSet<PickListEntity> PickLists => Set<PickListEntity>();

    public DbSet<WaveEntity> Waves => Set<WaveEntity>();

    public DbSet<WaveHistoryEntry> WaveHistoryEntries => Set<WaveHistoryEntry>();

    public DbSet<CrossDockTaskEntity> CrossDockTasks => Set<CrossDockTaskEntity>();

    public DbSet<CrossDockHistoryEntry> CrossDockHistoryEntries => Set<CrossDockHistoryEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("warehouse_management");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WarehouseManagementDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
