using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;
using ERP.Modules.Purchase.Infrastructure.Persistence.Sequences;
using GoodsReceiptEntity = global::ERP.Modules.Purchase.Domain.GoodsReceipts.GoodsReceipt;
using PurchaseOrderEntity = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrder;
using PurchaseRequestEntity = global::ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest;
using PurchaseReturnEntity = global::ERP.Modules.Purchase.Domain.PurchaseReturns.PurchaseReturn;
using RfqEntity = global::ERP.Modules.Purchase.Domain.Rfqs.Rfq;
using SupplierQuotationEntity = global::ERP.Modules.Purchase.Domain.SupplierQuotations.SupplierQuotation;

namespace ERP.Modules.Purchase.Infrastructure.Persistence;

public sealed class PurchaseDbContext(DbContextOptions<PurchaseDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<PurchaseRequestEntity> PurchaseRequests => Set<PurchaseRequestEntity>();

    public DbSet<RfqEntity> Rfqs => Set<RfqEntity>();

    public DbSet<RfqNumberSequence> RfqNumberSequences => Set<RfqNumberSequence>();

    public DbSet<SupplierQuotationEntity> SupplierQuotations => Set<SupplierQuotationEntity>();

    public DbSet<SupplierQuotationNumberSequence> SupplierQuotationNumberSequences => Set<SupplierQuotationNumberSequence>();

    public DbSet<PurchaseOrderEntity> PurchaseOrders => Set<PurchaseOrderEntity>();

    public DbSet<PurchaseOrderNumberSequence> PurchaseOrderNumberSequences => Set<PurchaseOrderNumberSequence>();

    public DbSet<GoodsReceiptEntity> GoodsReceipts => Set<GoodsReceiptEntity>();

    public DbSet<GoodsReceiptNumberSequence> GoodsReceiptNumberSequences => Set<GoodsReceiptNumberSequence>();

    public DbSet<PurchaseReturnEntity> PurchaseReturns => Set<PurchaseReturnEntity>();

    public DbSet<PurchaseReturnNumberSequence> PurchaseReturnNumberSequences => Set<PurchaseReturnNumberSequence>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("purchase");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PurchaseDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
