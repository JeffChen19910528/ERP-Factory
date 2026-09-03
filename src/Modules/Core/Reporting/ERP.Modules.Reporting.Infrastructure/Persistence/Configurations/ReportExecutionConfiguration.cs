using ERP.Modules.Reporting.Domain.ReportExecutions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Reporting.Infrastructure.Persistence.Configurations;

public sealed class ReportExecutionConfiguration : IEntityTypeConfiguration<ReportExecution>
{
    public void Configure(EntityTypeBuilder<ReportExecution> builder)
    {
        builder.ToTable("ReportExecution");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.ReportDefinitionId).IsRequired();
        builder.Property(r => r.RequestedBy).IsRequired();
        builder.Property(r => r.RequestedByName).HasMaxLength(200).IsRequired();
        builder.Property(r => r.RequestedAt).IsRequired();
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();
        builder.Property(r => r.OutputFormat).HasConversion<int>().IsRequired();
        builder.Property(r => r.NotificationRecipient).HasMaxLength(320);
        builder.Property(r => r.ResultFileReference).HasMaxLength(1000);
        builder.Property(r => r.ErrorMessage).HasMaxLength(2000);

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(r => new { r.TenantId, r.ReportDefinitionId, r.RequestedAt }).HasDatabaseName("IX_ReportExecution_Tenant_Definition_RequestedAt");
        builder.HasIndex(r => new { r.TenantId, r.Status }).HasDatabaseName("IX_ReportExecution_Tenant_Status");

        // Execution history is immutable/append-only in spirit (like AuditLog); soft delete is inherited
        // from AggregateRoot but this aggregate never calls Delete/Archive - the filter is kept for
        // consistency with every other aggregate's default query behavior.
        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Parameters, parameter =>
        {
            parameter.ToTable("ReportExecutionParameter");
            parameter.WithOwner().HasForeignKey("ReportExecutionId");
            parameter.HasKey(p => p.Id);
            parameter.Property(p => p.Name).HasMaxLength(100).IsRequired();
            parameter.Property(p => p.Value).HasMaxLength(2000).IsRequired();
            parameter.HasIndex("ReportExecutionId").HasDatabaseName("IX_ReportExecutionParameter_ReportExecutionId");
        });
        builder.Navigation(r => r.Parameters).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
