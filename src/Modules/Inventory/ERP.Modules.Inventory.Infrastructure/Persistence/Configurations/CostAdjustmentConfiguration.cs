using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CostAdjustmentAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostAdjustment;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class CostAdjustmentConfiguration : IEntityTypeConfiguration<CostAdjustmentAggregate>
{
    public void Configure(EntityTypeBuilder<CostAdjustmentAggregate> builder)
    {
        builder.ToTable("CostAdjustment");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.TenantId).IsRequired();
        builder.Property(a => a.CompanyId).IsRequired();
        builder.Property(a => a.ProductId).IsRequired();
        builder.Property(a => a.WarehouseId).IsRequired();
        builder.Property(a => a.Amount).HasColumnType("decimal(18,6)").IsRequired();
        // Optional - see Inventory Finance Readiness's currency-aware valuation requirement.
        builder.Property(a => a.CurrencyId);
        builder.Property(a => a.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(a => a.AdjustedAt).IsRequired();

        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.CreatedBy).IsRequired();
        builder.Property(a => a.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(a => new { a.CompanyId, a.ProductId, a.WarehouseId }).HasDatabaseName("IX_CostAdjustment_Company_Product_Warehouse");
        builder.HasIndex(a => a.TenantId).HasDatabaseName("IX_CostAdjustment_TenantId");

        builder.HasQueryFilter(a => a.DeletedAt == null);
    }
}
