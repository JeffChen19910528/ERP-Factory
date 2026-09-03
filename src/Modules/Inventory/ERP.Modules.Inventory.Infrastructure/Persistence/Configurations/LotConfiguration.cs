using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LotAggregate = global::ERP.Modules.Inventory.Domain.Lots.Lot;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class LotConfiguration : IEntityTypeConfiguration<LotAggregate>
{
    public void Configure(EntityTypeBuilder<LotAggregate> builder)
    {
        builder.ToTable("Lot");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.TenantId).IsRequired();
        builder.Property(l => l.CompanyId).IsRequired();
        builder.Property(l => l.ProductId).IsRequired();
        builder.Property(l => l.LotNumber).HasMaxLength(100).IsRequired();
        builder.Property(l => l.ManufacturingDate);
        builder.Property(l => l.ExpirationDate);
        builder.Property(l => l.SupplierLotNumber).HasMaxLength(100);
        builder.Property(l => l.Status).HasConversion<int>().IsRequired();
        builder.Property(l => l.Remark).HasMaxLength(1000);

        builder.Property(l => l.CreatedAt).IsRequired();
        builder.Property(l => l.CreatedBy).IsRequired();
        builder.Property(l => l.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(l => new { l.CompanyId, l.ProductId, l.LotNumber }).IsUnique().HasDatabaseName("UX_Lot_Company_Product_LotNumber");
        builder.HasIndex(l => l.TenantId).HasDatabaseName("IX_Lot_TenantId");
        builder.HasIndex(l => l.Status).HasDatabaseName("IX_Lot_Status");

        builder.HasQueryFilter(l => l.DeletedAt == null);
    }
}
