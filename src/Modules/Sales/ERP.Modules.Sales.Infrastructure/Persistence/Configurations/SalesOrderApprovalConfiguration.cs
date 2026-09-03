using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalesOrderApprovalEntity = global::ERP.Modules.Sales.Domain.SalesOrderApprovals.SalesOrderApproval;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Configurations;

public sealed class SalesOrderApprovalConfiguration : IEntityTypeConfiguration<SalesOrderApprovalEntity>
{
    public void Configure(EntityTypeBuilder<SalesOrderApprovalEntity> builder)
    {
        builder.ToTable("SalesOrderApproval");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.TenantId).IsRequired();
        builder.Property(a => a.CompanyId).IsRequired();
        builder.Property(a => a.SalesOrderId).IsRequired();
        builder.Property(a => a.Status).HasConversion<int>().IsRequired();
        builder.Property(a => a.CurrentLevel).IsRequired();
        builder.Property(a => a.WorkflowInstanceId);

        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.CreatedBy).IsRequired();
        builder.Property(a => a.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(a => a.SalesOrderId).IsUnique().HasDatabaseName("UX_SalesOrderApproval_SalesOrderId");
        builder.HasIndex(a => a.CompanyId).HasDatabaseName("IX_SalesOrderApproval_CompanyId");
        builder.HasIndex(a => a.Status).HasDatabaseName("IX_SalesOrderApproval_Status");
        builder.HasIndex(a => a.WorkflowInstanceId).HasDatabaseName("IX_SalesOrderApproval_WorkflowInstanceId");

        builder.HasQueryFilter(a => a.DeletedAt == null);

        builder.OwnsMany(a => a.Steps, step =>
        {
            step.ToTable("ApprovalStep");
            step.WithOwner().HasForeignKey("SalesOrderApprovalId");
            step.HasKey(s => s.Id);
            step.Property(s => s.StepNumber).IsRequired();
            step.Property(s => s.Level).IsRequired();
            step.Property(s => s.ApproverRole).HasMaxLength(100).IsRequired();
            step.Property(s => s.Status).HasConversion<int>().IsRequired();
            step.Property(s => s.AssignedApproverId);
            step.Property(s => s.DecidedByApproverId);
            step.Property(s => s.DueAt);
            step.HasIndex("SalesOrderApprovalId", "StepNumber").IsUnique().HasDatabaseName("UX_ApprovalStep_Approval_StepNumber");
        });
        builder.Navigation(a => a.Steps).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(a => a.History, history =>
        {
            history.ToTable("ApprovalHistoryEntry");
            history.WithOwner().HasForeignKey("SalesOrderApprovalId");
            history.HasKey(h => h.Id);
            history.Property(h => h.StepNumber);
            history.Property(h => h.ApproverId).IsRequired();
            history.Property(h => h.Decision).HasConversion<int>().IsRequired();
            history.Property(h => h.Reason).HasMaxLength(500);
            history.Property(h => h.DecidedAt).IsRequired();
            history.Property(h => h.PreviousStatus).HasConversion<int>().IsRequired();
            history.Property(h => h.NewStatus).HasConversion<int>().IsRequired();
        });
        builder.Navigation(a => a.History).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
