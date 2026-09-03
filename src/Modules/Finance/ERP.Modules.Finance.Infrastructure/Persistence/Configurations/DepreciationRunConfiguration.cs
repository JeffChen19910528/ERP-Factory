using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DepreciationRunAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRun;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class DepreciationRunConfiguration : IEntityTypeConfiguration<DepreciationRunAggregate>
{
    public void Configure(EntityTypeBuilder<DepreciationRunAggregate> builder)
    {
        builder.ToTable("DepreciationRun");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.CompanyId).IsRequired();
        builder.Property(r => r.RunNumber).HasMaxLength(50).IsRequired();
        builder.Property(r => r.FiscalPeriodId).IsRequired();
        builder.Property(r => r.RunDate).IsRequired();
        builder.Property(r => r.ScopeType).HasConversion<int>().IsRequired();
        builder.Property(r => r.ScopeAssetCategoryId);
        builder.Property(r => r.ScopeAssetIdsCsv).HasMaxLength(4000);
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();
        builder.Property(r => r.WorkflowInstanceId);
        builder.Property(r => r.RejectionReason).HasMaxLength(1000);

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.Ignore(r => r.ScopeAssetIds);

        builder.HasIndex(r => r.TenantId).HasDatabaseName("IX_DepreciationRun_TenantId");
        builder.HasIndex(r => r.CompanyId).HasDatabaseName("IX_DepreciationRun_CompanyId");
        builder.HasIndex(r => r.Status).HasDatabaseName("IX_DepreciationRun_Status");
        builder.HasIndex(r => r.WorkflowInstanceId).HasDatabaseName("IX_DepreciationRun_WorkflowInstanceId");
        builder.HasIndex(r => new { r.CompanyId, r.RunNumber }).IsUnique().HasDatabaseName("IX_DepreciationRun_CompanyId_RunNumber");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Lines, line =>
        {
            line.ToTable("DepreciationRunLine");
            line.WithOwner().HasForeignKey("DepreciationRunId");
            line.HasKey(l => l.Id);

            // CRITICAL: same ValueGeneratedNever() reminder as DepreciationSchedulePeriod above - a prior
            // sprint (Budget, then Fixed Asset) both hit and fixed this exact production bug.
            line.Property(l => l.Id).ValueGeneratedNever();

            line.Property(l => l.FixedAssetId).IsRequired();
            line.Property(l => l.DepreciationScheduleId).IsRequired();
            line.Property(l => l.DepreciationSchedulePeriodId);
            line.Property(l => l.DepreciationAmount).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.Outcome).HasConversion<int>().IsRequired();
            line.Property(l => l.SkipReason).HasMaxLength(500);
            line.Property(l => l.FailureReason).HasMaxLength(500);
            line.Property(l => l.VoucherId);

            line.HasIndex("DepreciationRunId").HasDatabaseName("IX_DepreciationRunLine_DepreciationRunId");
            line.HasIndex(l => l.FixedAssetId).HasDatabaseName("IX_DepreciationRunLine_FixedAssetId");
        });
        builder.Navigation(r => r.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
