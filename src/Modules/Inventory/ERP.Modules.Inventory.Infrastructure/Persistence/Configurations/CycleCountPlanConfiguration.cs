using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CycleCountPlanEntity = global::ERP.Modules.Inventory.Domain.CycleCounts.CycleCountPlan;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class CycleCountPlanConfiguration : IEntityTypeConfiguration<CycleCountPlanEntity>
{
    public void Configure(EntityTypeBuilder<CycleCountPlanEntity> builder)
    {
        builder.ToTable("CycleCountPlan");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.CompanyId).IsRequired();
        builder.Property(p => p.Code).HasMaxLength(50).IsRequired();
        builder.Property(p => p.WarehouseId).IsRequired();
        builder.Property(p => p.PlanDate).IsRequired();
        builder.Property(p => p.PlannedBy).IsRequired();
        builder.Property(p => p.PlannedByName).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Remark).HasMaxLength(1000);
        builder.Property(p => p.Status).HasConversion<int>().IsRequired();
        builder.Property(p => p.WorkflowInstanceId);

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.CreatedBy).IsRequired();
        builder.Property(p => p.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(p => new { p.CompanyId, p.Code }).IsUnique().HasDatabaseName("UX_CycleCountPlan_Company_Code");
        builder.HasIndex(p => p.TenantId).HasDatabaseName("IX_CycleCountPlan_TenantId");
        builder.HasIndex(p => p.WarehouseId).HasDatabaseName("IX_CycleCountPlan_WarehouseId");
        builder.HasIndex(p => p.Status).HasDatabaseName("IX_CycleCountPlan_Status");
        builder.HasIndex(p => p.WorkflowInstanceId).HasDatabaseName("IX_CycleCountPlan_WorkflowInstanceId");

        builder.HasQueryFilter(p => p.DeletedAt == null);

        builder.OwnsMany(p => p.Tasks, task =>
        {
            task.ToTable("CycleCountTask");
            task.WithOwner().HasForeignKey("CycleCountPlanId");
            task.HasKey(t => t.Id);
            task.Property(t => t.ProductId).IsRequired();
            task.Property(t => t.LotNumber).HasMaxLength(100);
            task.Property(t => t.BatchNumber).HasMaxLength(100);
            task.Property(t => t.SystemQuantity).HasColumnType("decimal(18,6)").IsRequired();
            task.Property(t => t.CountedQuantity).HasColumnType("decimal(18,6)");
            task.Property(t => t.Variance).HasColumnType("decimal(18,6)");
            task.Property(t => t.Status).HasConversion<int>().IsRequired();
            task.Property(t => t.RecountCount).IsRequired();
            task.Property(t => t.Remark).HasMaxLength(1000);

            task.HasIndex(t => t.ProductId).HasDatabaseName("IX_CycleCountTask_ProductId");
        });
        builder.Navigation(p => p.Tasks).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
