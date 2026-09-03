using ERP.Modules.Attachment.Domain.Attachments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Attachment.Infrastructure.Persistence.Configurations;

public sealed class AttachmentConfiguration : IEntityTypeConfiguration<AttachmentFile>
{
    public void Configure(EntityTypeBuilder<AttachmentFile> builder)
    {
        builder.ToTable("Attachment");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.TenantId).IsRequired();
        builder.Property(a => a.CompanyId).IsRequired();
        builder.Property(a => a.EntityType).HasMaxLength(200).IsRequired();
        builder.Property(a => a.EntityId).IsRequired();
        builder.Property(a => a.FileName).HasMaxLength(260).IsRequired();
        builder.Property(a => a.Description).HasMaxLength(2000);
        builder.Property(a => a.CurrentVersionNumber).IsRequired();

        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.CreatedBy).IsRequired();
        builder.Property(a => a.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(a => new { a.TenantId, a.CompanyId, a.EntityType, a.EntityId }).HasDatabaseName("IX_Attachment_Tenant_Company_Entity");

        // Soft delete - never hard-deleted (CLAUDE.md database rules).
        builder.HasQueryFilter(a => a.DeletedAt == null);

        builder.OwnsMany(a => a.Versions, version =>
        {
            version.ToTable("AttachmentVersion");
            version.WithOwner().HasForeignKey("AttachmentId");
            version.HasKey(v => v.Id);
            version.Property(v => v.VersionNumber).IsRequired();
            version.Property(v => v.StorageReference).HasMaxLength(1000).IsRequired();
            version.Property(v => v.FileName).HasMaxLength(260).IsRequired();
            version.Property(v => v.ContentType).HasMaxLength(200).IsRequired();
            version.Property(v => v.SizeBytes).IsRequired();
            version.Property(v => v.ContentHash).HasMaxLength(64).IsRequired();
            version.Property(v => v.UploadedBy).IsRequired();
            version.Property(v => v.UploadedAt).IsRequired();
            version.HasIndex("AttachmentId", nameof(AttachmentVersion.VersionNumber)).IsUnique().HasDatabaseName("IX_AttachmentVersion_AttachmentId_VersionNumber");
        });
        builder.Navigation(a => a.Versions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
