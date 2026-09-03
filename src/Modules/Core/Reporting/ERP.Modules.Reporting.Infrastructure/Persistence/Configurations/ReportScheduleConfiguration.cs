using ERP.Modules.Reporting.Domain.ReportSchedules;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Reporting.Infrastructure.Persistence.Configurations;

public sealed class ReportScheduleConfiguration : IEntityTypeConfiguration<ReportSchedule>
{
    public void Configure(EntityTypeBuilder<ReportSchedule> builder)
    {
        builder.ToTable("ReportSchedule");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.ReportDefinitionId).IsRequired();
        builder.Property(r => r.Name).HasMaxLength(200).IsRequired();
        builder.Property(r => r.CronExpression).HasMaxLength(100).IsRequired();
        builder.Property(r => r.OutputFormat).HasConversion<int>().IsRequired();
        builder.Property(r => r.RecipientEmail).HasMaxLength(320).IsRequired();
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(r => new { r.TenantId, r.ReportDefinitionId }).HasDatabaseName("IX_ReportSchedule_Tenant_Definition");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Parameters, parameter =>
        {
            parameter.ToTable("ReportScheduleParameter");
            parameter.WithOwner().HasForeignKey("ReportScheduleId");
            parameter.HasKey(p => p.Id);
            parameter.Property(p => p.Name).HasMaxLength(100).IsRequired();
            parameter.Property(p => p.Value).HasMaxLength(2000).IsRequired();
            parameter.HasIndex("ReportScheduleId").HasDatabaseName("IX_ReportScheduleParameter_ReportScheduleId");
        });
        builder.Navigation(r => r.Parameters).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
