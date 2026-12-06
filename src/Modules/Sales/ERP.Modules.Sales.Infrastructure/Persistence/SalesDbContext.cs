using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;
using QuotationEntity = global::ERP.Modules.Sales.Domain.Quotations.Quotation;
using SalesOrderEntity = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrder;
using SalesOrderApprovalEntity = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.SalesOrderApproval;
using SalesReturnEntity = global::ERP.Modules.Sales.Domain.SalesReturns.SalesReturn;
using ShipmentRequestEntity = global::ERP.Modules.Sales.Domain.ShipmentRequests.ShipmentRequest;
using ShipmentEntity = global::ERP.Modules.Sales.Domain.Shipments.Shipment;
using InvoiceRequestEntity = global::ERP.Modules.Sales.Domain.InvoiceRequests.InvoiceRequest;
using CustomerPriceEntity = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPrice;
using PromotionEntity = global::ERP.Modules.Sales.Domain.Promotions.Promotion;
using CommissionPlanEntity = global::ERP.Modules.Sales.Domain.CommissionPlans.CommissionPlan;
using CommissionCalculationEntity = global::ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation;

namespace ERP.Modules.Sales.Infrastructure.Persistence;

public sealed class SalesDbContext(DbContextOptions<SalesDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<QuotationEntity> Quotations => Set<QuotationEntity>();

    public DbSet<SalesOrderEntity> SalesOrders => Set<SalesOrderEntity>();

    public DbSet<SalesOrderApprovalEntity> SalesOrderApprovals => Set<SalesOrderApprovalEntity>();

    public DbSet<ShipmentRequestEntity> ShipmentRequests => Set<ShipmentRequestEntity>();

    public DbSet<ShipmentEntity> Shipments => Set<ShipmentEntity>();

    public DbSet<SalesReturnEntity> SalesReturns => Set<SalesReturnEntity>();

    public DbSet<InvoiceRequestEntity> InvoiceRequests => Set<InvoiceRequestEntity>();

    public DbSet<CustomerPriceEntity> CustomerPrices => Set<CustomerPriceEntity>();

    public DbSet<PromotionEntity> Promotions => Set<PromotionEntity>();

    public DbSet<CommissionPlanEntity> CommissionPlans => Set<CommissionPlanEntity>();

    public DbSet<CommissionCalculationEntity> CommissionCalculations => Set<CommissionCalculationEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("sales");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SalesDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
