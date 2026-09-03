using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CostingPolicyAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostingPolicy;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class CostingPolicyConfiguration : IEntityTypeConfiguration<CostingPolicyAggregate>
{
    public void Configure(EntityTypeBuilder<CostingPolicyAggregate> builder)
    {
        builder.ToTable("CostingPolicy");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.CompanyId).IsRequired();
        builder.Property(p => p.ProductId).IsRequired();
        builder.Property(p => p.WarehouseId).IsRequired();
        builder.Property(p => p.Method).HasConversion<int>().IsRequired();
        builder.Property(p => p.StandardCost).HasColumnType("decimal(18,6)");
        // Optional - see Inventory Finance Readiness's currency-aware valuation requirement.
        builder.Property(p => p.CurrencyId);
        builder.Property(p => p.LastRecalculatedOnHandQuantity).HasColumnType("decimal(18,6)").IsRequired();
        builder.Property(p => p.LastRecalculatedAverageCost).HasColumnType("decimal(18,6)").IsRequired();
        builder.Property(p => p.LastRecalculatedTotalValue).HasColumnType("decimal(18,6)").IsRequired();
        builder.Property(p => p.LastRecalculatedAt);

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.CreatedBy).IsRequired();
        builder.Property(p => p.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(p => new { p.CompanyId, p.ProductId, p.WarehouseId }).IsUnique().HasDatabaseName("UX_CostingPolicy_Company_Product_Warehouse");
        builder.HasIndex(p => p.TenantId).HasDatabaseName("IX_CostingPolicy_TenantId");

        builder.HasQueryFilter(p => p.DeletedAt == null);
    }
}
