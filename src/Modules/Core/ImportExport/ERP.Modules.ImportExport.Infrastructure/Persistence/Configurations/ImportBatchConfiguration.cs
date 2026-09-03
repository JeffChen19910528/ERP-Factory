using ERP.Modules.ImportExport.Domain.ImportBatches;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.ImportExport.Infrastructure.Persistence.Configurations;

public sealed class ImportBatchConfiguration : IEntityTypeConfiguration<ImportBatch>
{
    public void Configure(EntityTypeBuilder<ImportBatch> builder)
    {
        builder.ToTable("ImportBatch");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.TenantId).IsRequired();
        builder.Property(b => b.EntityKey).HasMaxLength(200).IsRequired();
        builder.Property(b => b.FileReference).HasMaxLength(1000).IsRequired();
        builder.Property(b => b.OriginalFileName).HasMaxLength(260).IsRequired();
        builder.Property(b => b.Format).HasConversion<int>().IsRequired();
        builder.Property(b => b.Status).HasConversion<int>().IsRequired();
        builder.Property(b => b.RequestedBy).IsRequired();
        builder.Property(b => b.RequestedByName).HasMaxLength(200).IsRequired();
        builder.Property(b => b.UploadedAt).IsRequired();
        builder.Property(b => b.ValidationReportJson);
        builder.Property(b => b.ErrorMessage).HasMaxLength(2000);

        builder.Property(b => b.CreatedAt).IsRequired();
        builder.Property(b => b.CreatedBy).IsRequired();
        builder.Property(b => b.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(b => new { b.TenantId, b.EntityKey, b.UploadedAt }).HasDatabaseName("IX_ImportBatch_Tenant_EntityKey_UploadedAt");
        builder.HasIndex(b => new { b.TenantId, b.Status }).HasDatabaseName("IX_ImportBatch_Tenant_Status");

        // Import history is append-only in spirit (like AuditLog/ReportExecution) - the batch's own row is
        // never soft-deleted; the filter is kept only for consistency with every other aggregate's default.
        builder.HasQueryFilter(b => b.DeletedAt == null);

        builder.OwnsMany(b => b.Rows, row =>
        {
            row.ToTable("ImportBatchRow");
            row.WithOwner().HasForeignKey("ImportBatchId");
            row.HasKey(r => r.Id);
            row.Property(r => r.RowNumber).IsRequired();
            row.Property(r => r.Operation).HasConversion<int>().IsRequired();
            row.Property(r => r.EntityId).HasMaxLength(500);
            row.Property(r => r.ErrorMessage).HasMaxLength(2000);
            row.Property(r => r.RollbackErrorMessage).HasMaxLength(2000);
            row.HasIndex("ImportBatchId").HasDatabaseName("IX_ImportBatchRow_ImportBatchId");
        });
        builder.Navigation(b => b.Rows).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
