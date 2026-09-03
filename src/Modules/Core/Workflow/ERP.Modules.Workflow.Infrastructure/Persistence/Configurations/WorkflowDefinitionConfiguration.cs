using ERP.Modules.Workflow.Domain.Definitions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Workflow.Infrastructure.Persistence.Configurations;

public sealed class WorkflowDefinitionConfiguration : IEntityTypeConfiguration<WorkflowDefinition>
{
    public void Configure(EntityTypeBuilder<WorkflowDefinition> builder)
    {
        builder.ToTable("WorkflowDefinition");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.TenantId).IsRequired();
        builder.Property(w => w.Code).HasMaxLength(50).IsRequired();
        builder.Property(w => w.Name).HasMaxLength(200).IsRequired();
        builder.Property(w => w.Type).HasConversion<int>().IsRequired();
        builder.Property(w => w.TargetModule).HasMaxLength(50).IsRequired();
        builder.Property(w => w.Status).HasConversion<int>().IsRequired();

        builder.Property(w => w.CreatedAt).IsRequired();
        builder.Property(w => w.CreatedBy).IsRequired();
        builder.Property(w => w.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(w => new { w.TenantId, w.Code }).IsUnique().HasDatabaseName("UX_WorkflowDefinition_Tenant_Code");
        builder.HasIndex(w => w.TargetModule).HasDatabaseName("IX_WorkflowDefinition_TargetModule");

        builder.HasQueryFilter(w => w.DeletedAt == null);

        builder.OwnsMany(w => w.Steps, step =>
        {
            step.ToTable("WorkflowStepDefinition");
            step.WithOwner().HasForeignKey("WorkflowDefinitionId");
            step.HasKey(s => s.Id);
            step.Property(s => s.Level).IsRequired();
            step.HasIndex("WorkflowDefinitionId", nameof(WorkflowStepDefinition.Level)).IsUnique().HasDatabaseName("UX_WorkflowStep_Definition_Level");
        });
        builder.Navigation(w => w.Steps).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
