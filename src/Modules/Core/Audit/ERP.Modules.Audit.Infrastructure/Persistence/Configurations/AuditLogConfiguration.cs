using ERP.Modules.Audit.Domain.AuditLogs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Audit.Infrastructure.Persistence.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("AuditLog");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.TenantId).IsRequired();
        builder.Property(a => a.ActorId).IsRequired();
        builder.Property(a => a.ActorName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.ModuleName).HasMaxLength(50).IsRequired();
        builder.Property(a => a.EntityName).HasMaxLength(100).IsRequired();
        builder.Property(a => a.EntityId).HasMaxLength(100);
        builder.Property(a => a.Action).HasMaxLength(50).IsRequired();
        builder.Property(a => a.OccurredAt).IsRequired();

        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.CreatedBy).IsRequired();
        builder.Property(a => a.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(a => new { a.TenantId, a.ModuleName, a.EntityName, a.EntityId }).HasDatabaseName("IX_AuditLog_Tenant_Module_Entity");
        builder.HasIndex(a => a.OccurredAt).HasDatabaseName("IX_AuditLog_OccurredAt");

        // Deliberately no HasQueryFilter(DeletedAt == null) - AuditLog is never soft-deleted either;
        // DeletedAt/DeletedBy on the shared AggregateRoot base simply stay null forever for this type.
    }
}
