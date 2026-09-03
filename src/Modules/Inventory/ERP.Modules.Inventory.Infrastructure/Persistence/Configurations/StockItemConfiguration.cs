using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockItemEntity = global::ERP.Modules.Inventory.Domain.Stock.StockItem;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class StockItemConfiguration : IEntityTypeConfiguration<StockItemEntity>
{
    public void Configure(EntityTypeBuilder<StockItemEntity> builder)
    {
        builder.ToTable("StockItem");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.CompanyId).IsRequired();
        builder.Property(s => s.ProductId).IsRequired();
        builder.Property(s => s.WarehouseId).IsRequired();
        builder.Property(s => s.LotNumber).HasMaxLength(100);
        builder.Property(s => s.BatchNumber).HasMaxLength(100);
        builder.Property(s => s.ExpirationDate);
        builder.Property(s => s.ReceivedDate).IsRequired();
        builder.Property(s => s.OnHandQuantity).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(s => s.ReservedQuantity).HasColumnType("decimal(18,4)").IsRequired();
        builder.Ignore(s => s.AvailableQuantity);

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.CreatedBy).IsRequired();
        builder.Property(s => s.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(s => new { s.CompanyId, s.ProductId, s.WarehouseId }).HasDatabaseName("IX_StockItem_Company_Product_Warehouse");
        builder.HasIndex(s => s.ExpirationDate).HasDatabaseName("IX_StockItem_ExpirationDate");
        builder.HasIndex(s => s.ReceivedDate).HasDatabaseName("IX_StockItem_ReceivedDate");

        builder.HasQueryFilter(s => s.DeletedAt == null);
    }
}
