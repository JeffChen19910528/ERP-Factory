using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BinAggregate = global::ERP.Modules.WarehouseManagement.Domain.Bins.Bin;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Configurations;

public sealed class BinConfiguration : IEntityTypeConfiguration<BinAggregate>
{
    public void Configure(EntityTypeBuilder<BinAggregate> builder)
    {
        builder.ToTable("Bin");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.TenantId).IsRequired();
        builder.Property(b => b.CompanyId).IsRequired();
        builder.Property(b => b.WarehouseId).IsRequired();
        builder.Property(b => b.Code).HasMaxLength(50).IsRequired();
        builder.Property(b => b.ZoneCode).HasMaxLength(50).IsRequired();
        builder.Property(b => b.AisleCode).HasMaxLength(50).IsRequired();
        builder.Property(b => b.RackCode).HasMaxLength(50).IsRequired();
        builder.Property(b => b.ShelfCode).HasMaxLength(50).IsRequired();
        builder.Property(b => b.BinType).HasConversion<int>().IsRequired();
        builder.Property(b => b.Status).HasConversion<int>().IsRequired();
        builder.Property(b => b.CapacityMaxQuantity).HasColumnType("decimal(18,6)");
        builder.Property(b => b.CapacityUnitOfMeasure).HasMaxLength(50);
        builder.Property(b => b.Remark).HasMaxLength(1000);

        builder.Property(b => b.CreatedAt).IsRequired();
        builder.Property(b => b.CreatedBy).IsRequired();
        builder.Property(b => b.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(b => new { b.CompanyId, b.WarehouseId, b.Code }).IsUnique().HasDatabaseName("UX_Bin_Company_Warehouse_Code");
        builder.HasIndex(b => b.TenantId).HasDatabaseName("IX_Bin_TenantId");
        builder.HasIndex(b => b.WarehouseId).HasDatabaseName("IX_Bin_WarehouseId");
        builder.HasIndex(b => b.ZoneCode).HasDatabaseName("IX_Bin_ZoneCode");
        builder.HasIndex(b => b.AisleCode).HasDatabaseName("IX_Bin_AisleCode");
        builder.HasIndex(b => b.RackCode).HasDatabaseName("IX_Bin_RackCode");
        builder.HasIndex(b => b.ShelfCode).HasDatabaseName("IX_Bin_ShelfCode");
        builder.HasIndex(b => b.BinType).HasDatabaseName("IX_Bin_BinType");
        builder.HasIndex(b => b.Status).HasDatabaseName("IX_Bin_Status");

        builder.HasQueryFilter(b => b.DeletedAt == null);
    }
}
