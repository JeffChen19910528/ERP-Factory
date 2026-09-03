using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CostLayerAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostLayer;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class CostLayerConfiguration : IEntityTypeConfiguration<CostLayerAggregate>
{
    public void Configure(EntityTypeBuilder<CostLayerAggregate> builder)
    {
        builder.ToTable("CostLayer");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.TenantId).IsRequired();
        builder.Property(l => l.CompanyId).IsRequired();
        builder.Property(l => l.ProductId).IsRequired();
        builder.Property(l => l.WarehouseId).IsRequired();
        builder.Property(l => l.LotNumber).HasMaxLength(100);
        builder.Property(l => l.Quantity).HasColumnType("decimal(18,6)").IsRequired();
        builder.Property(l => l.RemainingQuantity).HasColumnType("decimal(18,6)").IsRequired();
        builder.Property(l => l.UnitCost).HasColumnType("decimal(18,6)").IsRequired();
        // Optional - see Inventory Finance Readiness's currency-aware valuation requirement.
        builder.Property(l => l.CurrencyId);
        builder.Property(l => l.ReceivedDate).IsRequired();
        builder.Property(l => l.ReferenceType).HasMaxLength(100).IsRequired();
        builder.Property(l => l.ReferenceId).IsRequired();

        builder.Property(l => l.CreatedAt).IsRequired();
        builder.Property(l => l.CreatedBy).IsRequired();
        builder.Property(l => l.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(l => new { l.CompanyId, l.ProductId, l.WarehouseId }).HasDatabaseName("IX_CostLayer_Company_Product_Warehouse");
        builder.HasIndex(l => l.TenantId).HasDatabaseName("IX_CostLayer_TenantId");

        builder.HasQueryFilter(l => l.DeletedAt == null);
    }
}
