using ERP.Modules.Reporting.Domain.ReportDefinitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Reporting.Infrastructure.Persistence.Configurations;

public sealed class ReportDefinitionConfiguration : IEntityTypeConfiguration<ReportDefinition>
{
    public void Configure(EntityTypeBuilder<ReportDefinition> builder)
    {
        builder.ToTable("ReportDefinition");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.Code).HasMaxLength(50).IsRequired();
        builder.Property(r => r.Name).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(1000);
        builder.Property(r => r.ProviderKey).HasMaxLength(100).IsRequired();
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();

        // ReportTemplate is pure layout/formatting metadata (columns/labels/order/format/grouping/sort) -
        // stored as a single JSON column per database-standard.md's "JSON allowed only for
        // Configuration/Metadata" exception. Never SQL, never an expression.
        builder.Property(r => r.Template)
            .HasConversion(new ReportTemplateValueConverter())
            .HasColumnName("TemplateJson")
            .IsRequired();

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(r => new { r.TenantId, r.Code }).IsUnique().HasDatabaseName("UX_ReportDefinition_Tenant_Code");
        builder.HasIndex(r => new { r.TenantId, r.ProviderKey, r.Status }).HasDatabaseName("IX_ReportDefinition_Tenant_ProviderKey_Status");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Parameters, parameter =>
        {
            parameter.ToTable("ReportParameter");
            parameter.WithOwner().HasForeignKey("ReportDefinitionId");
            parameter.HasKey(p => p.Id);
            parameter.Property(p => p.Name).HasMaxLength(100).IsRequired();
            parameter.Property(p => p.DataType).HasConversion<int>().IsRequired();
            parameter.Property(p => p.DefaultValue).HasMaxLength(500);
            parameter.HasIndex("ReportDefinitionId").HasDatabaseName("IX_ReportParameter_ReportDefinitionId");
        });
        builder.Navigation(r => r.Parameters).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
