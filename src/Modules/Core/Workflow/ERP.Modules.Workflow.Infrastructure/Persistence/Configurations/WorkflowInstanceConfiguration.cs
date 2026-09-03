using ERP.Modules.Workflow.Domain.Instances;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Workflow.Infrastructure.Persistence.Configurations;

public sealed class WorkflowInstanceConfiguration : IEntityTypeConfiguration<WorkflowInstance>
{
    public void Configure(EntityTypeBuilder<WorkflowInstance> builder)
    {
        builder.ToTable("WorkflowInstance");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.TenantId).IsRequired();
        builder.Property(w => w.WorkflowDefinitionId).IsRequired();
        builder.Property(w => w.TargetModule).HasMaxLength(50).IsRequired();
        builder.Property(w => w.TargetEntityId).HasMaxLength(100).IsRequired();
        builder.Property(w => w.State).HasConversion<int>().IsRequired();
        builder.Property(w => w.CurrentLevel).IsRequired();
        builder.Property(w => w.MaxLevel).IsRequired();

        builder.Property(w => w.CreatedAt).IsRequired();
        builder.Property(w => w.CreatedBy).IsRequired();
        builder.Property(w => w.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(w => new { w.TargetModule, w.TargetEntityId }).HasDatabaseName("IX_WorkflowInstance_Target");
        builder.HasIndex(w => new { w.TenantId, w.State }).HasDatabaseName("IX_WorkflowInstance_Tenant_State");

        builder.HasQueryFilter(w => w.DeletedAt == null);

        builder.OwnsMany(w => w.History, history =>
        {
            history.ToTable("WorkflowHistory");
            history.WithOwner().HasForeignKey("WorkflowInstanceId");
            history.HasKey(h => h.Id);
            history.Property(h => h.FromState).HasConversion<int>().IsRequired();
            history.Property(h => h.ToState).HasConversion<int>().IsRequired();
            history.Property(h => h.Action).HasMaxLength(50).IsRequired();
            history.Property(h => h.ActorId).IsRequired();
            history.Property(h => h.Comment).HasMaxLength(1000);
            history.Property(h => h.OccurredAt).IsRequired();
        });
        builder.Navigation(w => w.History).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
