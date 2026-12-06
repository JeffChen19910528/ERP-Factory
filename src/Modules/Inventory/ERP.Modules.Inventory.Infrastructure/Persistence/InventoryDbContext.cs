using ERP.Modules.Inventory.Infrastructure.Persistence.Sequences;
using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;
using StockItemEntity = global::ERP.Modules.Inventory.Domain.Stock.StockItem;
using InventoryReservationEntity = global::ERP.Modules.Inventory.Domain.Reservations.InventoryReservation;
using InventoryTransactionEntity = global::ERP.Modules.Inventory.Domain.Transactions.InventoryTransaction;
using CycleCountPlanEntity = global::ERP.Modules.Inventory.Domain.CycleCounts.CycleCountPlan;
using StockAdjustmentEntity = global::ERP.Modules.Inventory.Domain.StockAdjustments.StockAdjustment;
using StockTransferEntity = global::ERP.Modules.Inventory.Domain.StockTransfers.StockTransfer;
using LotEntity = global::ERP.Modules.Inventory.Domain.Lots.Lot;
using BatchEntity = global::ERP.Modules.Inventory.Domain.Batches.Batch;
using SerialEntity = global::ERP.Modules.Inventory.Domain.Serials.Serial;
using CostingPolicyEntity = global::ERP.Modules.Inventory.Domain.Costing.CostingPolicy;
using CostLayerEntity = global::ERP.Modules.Inventory.Domain.Costing.CostLayer;
using CostAdjustmentEntity = global::ERP.Modules.Inventory.Domain.Costing.CostAdjustment;

namespace ERP.Modules.Inventory.Infrastructure.Persistence;

public sealed class InventoryDbContext(DbContextOptions<InventoryDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<LotEntity> Lots => Set<LotEntity>();

    public DbSet<BatchEntity> Batches => Set<BatchEntity>();

    public DbSet<SerialEntity> Serials => Set<SerialEntity>();

    public DbSet<StockItemEntity> StockItems => Set<StockItemEntity>();

    public DbSet<InventoryReservationEntity> Reservations => Set<InventoryReservationEntity>();

    public DbSet<InventoryTransactionEntity> InventoryTransactions => Set<InventoryTransactionEntity>();

    public DbSet<CycleCountPlanEntity> CycleCountPlans => Set<CycleCountPlanEntity>();

    public DbSet<CycleCountNumberSequence> CycleCountNumberSequences => Set<CycleCountNumberSequence>();

    public DbSet<StockAdjustmentEntity> StockAdjustments => Set<StockAdjustmentEntity>();

    public DbSet<StockAdjustmentNumberSequence> StockAdjustmentNumberSequences => Set<StockAdjustmentNumberSequence>();

    public DbSet<StockTransferEntity> StockTransfers => Set<StockTransferEntity>();

    public DbSet<StockTransferNumberSequence> StockTransferNumberSequences => Set<StockTransferNumberSequence>();

    public DbSet<CostingPolicyEntity> CostingPolicies => Set<CostingPolicyEntity>();

    public DbSet<CostLayerEntity> CostLayers => Set<CostLayerEntity>();

    public DbSet<CostAdjustmentEntity> CostAdjustments => Set<CostAdjustmentEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("inventory");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(InventoryDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
