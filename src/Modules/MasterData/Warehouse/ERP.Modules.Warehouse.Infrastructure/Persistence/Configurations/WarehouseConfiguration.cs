using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WarehouseEntity = global::ERP.Modules.Warehouse.Domain.Warehouses.Warehouse;

namespace ERP.Modules.Warehouse.Infrastructure.Persistence.Configurations;

public sealed class WarehouseConfiguration : IEntityTypeConfiguration<WarehouseEntity>
{
    public void Configure(EntityTypeBuilder<WarehouseEntity> builder)
    {
        builder.ToTable("Warehouse");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.TenantId).IsRequired();
        builder.Property(w => w.CompanyId).IsRequired();
        builder.Property(w => w.Code).HasMaxLength(50).IsRequired();
        builder.Property(w => w.Name).HasMaxLength(200).IsRequired();
        builder.Property(w => w.Type).HasConversion<int>().IsRequired();
        builder.Property(w => w.Status).HasConversion<int>().IsRequired();
        builder.Property(w => w.IsDefault).IsRequired();
        builder.Property(w => w.Line1).HasMaxLength(200);
        builder.Property(w => w.City).HasMaxLength(100);
        builder.Property(w => w.PostalCode).HasMaxLength(20);
        builder.Property(w => w.CountryCode).HasMaxLength(2);

        builder.Property(w => w.CreatedAt).IsRequired();
        builder.Property(w => w.CreatedBy).IsRequired();
        builder.Property(w => w.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(w => new { w.CompanyId, w.Code }).IsUnique().HasDatabaseName("UX_Warehouse_Company_Code");
        builder.HasIndex(w => w.TenantId).HasDatabaseName("IX_Warehouse_TenantId");
        builder.HasIndex(w => w.Status).HasDatabaseName("IX_Warehouse_Status");
        builder.HasIndex(w => new { w.CompanyId, w.IsDefault }).HasDatabaseName("IX_Warehouse_Company_IsDefault");

        builder.HasQueryFilter(w => w.DeletedAt == null);

        builder.OwnsMany(w => w.Zones, zone =>
        {
            zone.ToTable("WarehouseZone");
            zone.WithOwner().HasForeignKey("WarehouseId");
            zone.HasKey(z => z.Id);
            zone.Property(z => z.Code).HasMaxLength(50).IsRequired();
            zone.Property(z => z.Name).HasMaxLength(200).IsRequired();
            zone.HasIndex("WarehouseId", nameof(ERP.Modules.Warehouse.Domain.Warehouses.WarehouseZone.Code)).IsUnique().HasDatabaseName("UX_WarehouseZone_Warehouse_Code");
        });
        builder.Navigation(w => w.Zones).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
