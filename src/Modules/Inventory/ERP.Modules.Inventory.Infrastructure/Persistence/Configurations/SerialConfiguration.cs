using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SerialAggregate = global::ERP.Modules.Inventory.Domain.Serials.Serial;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class SerialConfiguration : IEntityTypeConfiguration<SerialAggregate>
{
    public void Configure(EntityTypeBuilder<SerialAggregate> builder)
    {
        builder.ToTable("Serial");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.CompanyId).IsRequired();
        builder.Property(s => s.ProductId).IsRequired();
        builder.Property(s => s.SerialNumber).HasMaxLength(100).IsRequired();
        builder.Property(s => s.LotId);
        builder.Property(s => s.BatchId);
        builder.Property(s => s.Status).HasConversion<int>().IsRequired();
        builder.Property(s => s.Remark).HasMaxLength(1000);

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.CreatedBy).IsRequired();
        builder.Property(s => s.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(s => new { s.CompanyId, s.ProductId, s.SerialNumber }).IsUnique().HasDatabaseName("UX_Serial_Company_Product_SerialNumber");
        builder.HasIndex(s => s.TenantId).HasDatabaseName("IX_Serial_TenantId");
        builder.HasIndex(s => s.Status).HasDatabaseName("IX_Serial_Status");
        builder.HasIndex(s => s.LotId).HasDatabaseName("IX_Serial_LotId");
        builder.HasIndex(s => s.BatchId).HasDatabaseName("IX_Serial_BatchId");

        builder.HasQueryFilter(s => s.DeletedAt == null);
    }
}
