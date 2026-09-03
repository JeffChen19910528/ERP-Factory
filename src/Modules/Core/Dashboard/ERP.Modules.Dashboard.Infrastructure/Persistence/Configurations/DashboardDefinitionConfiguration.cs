using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Dashboard.Infrastructure.Persistence.Configurations;

public sealed class DashboardDefinitionConfiguration : IEntityTypeConfiguration<DashboardDefinition>
{
    public void Configure(EntityTypeBuilder<DashboardDefinition> builder)
    {
        builder.ToTable("DashboardDefinition");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.TenantId).IsRequired();
        builder.Property(d => d.Code).HasMaxLength(50).IsRequired();
        builder.Property(d => d.Name).HasMaxLength(200).IsRequired();
        builder.Property(d => d.Category).HasMaxLength(100).IsRequired();
        builder.Property(d => d.Description).HasMaxLength(1000);
        builder.Property(d => d.RequiredPermission).HasMaxLength(150);
        builder.Property(d => d.Status).HasConversion<int>().IsRequired();

        builder.Property(d => d.Layout)
            .HasConversion(new DashboardLayoutValueConverter())
            .HasColumnName("LayoutJson")
            .IsRequired();

        builder.Property(d => d.CreatedAt).IsRequired();
        builder.Property(d => d.CreatedBy).IsRequired();
        builder.Property(d => d.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(d => new { d.TenantId, d.Code }).IsUnique().HasDatabaseName("UX_DashboardDefinition_Tenant_Code");
        builder.HasIndex(d => new { d.TenantId, d.Category, d.Status }).HasDatabaseName("IX_DashboardDefinition_Tenant_Category_Status");

        builder.HasQueryFilter(d => d.DeletedAt == null);

        builder.OwnsMany(d => d.Widgets, widget =>
        {
            widget.ToTable("DashboardWidget");
            widget.WithOwner().HasForeignKey("DashboardDefinitionId");
            widget.HasKey(w => w.Id);

            widget.Property(w => w.WidgetType).HasConversion<int>().IsRequired();
            widget.Property(w => w.Title).HasMaxLength(200).IsRequired();
            widget.Property(w => w.ProviderKey).HasMaxLength(100).IsRequired();
            widget.Property(w => w.ValueColumn).HasMaxLength(100);
            widget.Property(w => w.Aggregation).HasConversion<int?>();
            widget.Property(w => w.ChartType).HasConversion<int?>();
            widget.Property(w => w.LabelColumn).HasMaxLength(100);
            widget.Property(w => w.DrillDownTargetType).HasConversion<int>().IsRequired();

            widget.HasIndex("DashboardDefinitionId").HasDatabaseName("IX_DashboardWidget_DashboardDefinitionId");

            widget.OwnsMany(w => w.ParameterValues, parameter =>
            {
                parameter.ToTable("DashboardWidgetParameterValue");
                parameter.WithOwner().HasForeignKey("DashboardWidgetId");
                parameter.HasKey(p => p.Id);
                parameter.Property(p => p.Name).HasMaxLength(100).IsRequired();
                parameter.Property(p => p.Value).HasMaxLength(2000).IsRequired();
                parameter.HasIndex("DashboardWidgetId").HasDatabaseName("IX_DashboardWidgetParameterValue_DashboardWidgetId");
            });
            widget.Navigation(w => w.ParameterValues).UsePropertyAccessMode(PropertyAccessMode.Field);

            widget.OwnsMany(w => w.SeriesColumns, series =>
            {
                series.ToTable("DashboardWidgetSeriesColumn");
                series.WithOwner().HasForeignKey("DashboardWidgetId");
                series.HasKey(s => s.Id);
                series.Property(s => s.ColumnName).HasMaxLength(100).IsRequired();
                series.Property(s => s.SeriesLabel).HasMaxLength(200).IsRequired();
                series.HasIndex("DashboardWidgetId").HasDatabaseName("IX_DashboardWidgetSeriesColumn_DashboardWidgetId");
            });
            widget.Navigation(w => w.SeriesColumns).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Navigation(d => d.Widgets).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
