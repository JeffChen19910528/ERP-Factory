using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BatchAggregate = global::ERP.Modules.Inventory.Domain.Batches.Batch;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class BatchConfiguration : IEntityTypeConfiguration<BatchAggregate>
{
    public void Configure(EntityTypeBuilder<BatchAggregate> builder)
    {
        builder.ToTable("Batch");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.TenantId).IsRequired();
        builder.Property(b => b.CompanyId).IsRequired();
        builder.Property(b => b.ProductId).IsRequired();
        builder.Property(b => b.BatchNumber).HasMaxLength(100).IsRequired();
        builder.Property(b => b.LotId);
        builder.Property(b => b.ManufacturingDate);
        builder.Property(b => b.ExpirationDate);
        builder.Property(b => b.SupplierBatchNumber).HasMaxLength(100);
        builder.Property(b => b.Status).HasConversion<int>().IsRequired();
        builder.Property(b => b.Remark).HasMaxLength(1000);

        builder.Property(b => b.CreatedAt).IsRequired();
        builder.Property(b => b.CreatedBy).IsRequired();
        builder.Property(b => b.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(b => new { b.CompanyId, b.ProductId, b.BatchNumber }).IsUnique().HasDatabaseName("UX_Batch_Company_Product_BatchNumber");
        builder.HasIndex(b => b.TenantId).HasDatabaseName("IX_Batch_TenantId");
        builder.HasIndex(b => b.Status).HasDatabaseName("IX_Batch_Status");
        builder.HasIndex(b => b.LotId).HasDatabaseName("IX_Batch_LotId");

        builder.HasQueryFilter(b => b.DeletedAt == null);
    }
}
