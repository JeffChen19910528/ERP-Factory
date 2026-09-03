using ERP.Modules.ImportExport.Domain.ExportBatches;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.ImportExport.Infrastructure.Persistence.Configurations;

public sealed class ExportBatchConfiguration : IEntityTypeConfiguration<ExportBatch>
{
    public void Configure(EntityTypeBuilder<ExportBatch> builder)
    {
        builder.ToTable("ExportBatch");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.TenantId).IsRequired();
        builder.Property(b => b.EntityKey).HasMaxLength(200).IsRequired();
        builder.Property(b => b.RequestedBy).IsRequired();
        builder.Property(b => b.RequestedByName).HasMaxLength(200).IsRequired();
        builder.Property(b => b.RequestedAt).IsRequired();
        builder.Property(b => b.Status).HasConversion<int>().IsRequired();
        builder.Property(b => b.Format).HasConversion<int>().IsRequired();
        builder.Property(b => b.NotificationRecipient).HasMaxLength(320);
        builder.Property(b => b.ResultFileReference).HasMaxLength(1000);
        builder.Property(b => b.ErrorMessage).HasMaxLength(2000);

        builder.Property(b => b.CreatedAt).IsRequired();
        builder.Property(b => b.CreatedBy).IsRequired();
        builder.Property(b => b.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(b => new { b.TenantId, b.EntityKey, b.RequestedAt }).HasDatabaseName("IX_ExportBatch_Tenant_EntityKey_RequestedAt");
        builder.HasIndex(b => new { b.TenantId, b.Status }).HasDatabaseName("IX_ExportBatch_Tenant_Status");

        builder.HasQueryFilter(b => b.DeletedAt == null);

        builder.OwnsMany(b => b.Parameters, parameter =>
        {
            parameter.ToTable("ExportBatchParameter");
            parameter.WithOwner().HasForeignKey("ExportBatchId");
            parameter.HasKey(p => p.Id);
            parameter.Property(p => p.Name).HasMaxLength(100).IsRequired();
            parameter.Property(p => p.Value).HasMaxLength(2000).IsRequired();
            parameter.HasIndex("ExportBatchId").HasDatabaseName("IX_ExportBatchParameter_ExportBatchId");
        });
        builder.Navigation(b => b.Parameters).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
