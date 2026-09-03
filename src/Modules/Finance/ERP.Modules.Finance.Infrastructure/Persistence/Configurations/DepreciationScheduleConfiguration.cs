using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using DepreciationScheduleAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationSchedule;
using DepreciationSchedulePeriodAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationSchedulePeriod;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class DepreciationScheduleConfiguration : IEntityTypeConfiguration<DepreciationScheduleAggregate>
{
    public void Configure(EntityTypeBuilder<DepreciationScheduleAggregate> builder)
    {
        builder.ToTable("DepreciationSchedule");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.CompanyId).IsRequired();
        builder.Property(s => s.FixedAssetId).IsRequired();
        builder.Property(s => s.AssetCategoryId).IsRequired();
        builder.Property(s => s.Method).HasConversion<int>().IsRequired();
        builder.Property(s => s.DepreciableBase).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(s => s.ResidualValue).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(s => s.UsefulLifeMonths);
        builder.Property(s => s.DepreciationRate).HasColumnType("decimal(9,6)");
        builder.Property(s => s.TotalProductionUnits).HasColumnType("decimal(18,4)");
        builder.Property(s => s.DepreciationStartDate).IsRequired();
        builder.Property(s => s.DepreciationEndDate);
        builder.Property(s => s.Frequency).HasConversion<int>().IsRequired();
        builder.Property(s => s.Status).HasConversion<int>().IsRequired();

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.CreatedBy).IsRequired();
        builder.Property(s => s.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(s => s.TenantId).HasDatabaseName("IX_DepreciationSchedule_TenantId");
        builder.HasIndex(s => s.CompanyId).HasDatabaseName("IX_DepreciationSchedule_CompanyId");
        builder.HasIndex(s => s.FixedAssetId).HasDatabaseName("IX_DepreciationSchedule_FixedAssetId");
        builder.HasIndex(s => s.AssetCategoryId).HasDatabaseName("IX_DepreciationSchedule_AssetCategoryId");
        builder.HasIndex(s => s.Status).HasDatabaseName("IX_DepreciationSchedule_Status");

        builder.HasQueryFilter(s => s.DeletedAt == null);

        builder.OwnsMany(s => s.Periods, period =>
        {
            period.ToTable("DepreciationSchedulePeriod");
            period.WithOwner().HasForeignKey("DepreciationScheduleId");
            period.HasKey(p => p.Id);

            // CRITICAL (docs/specifications/usecases/finance/DepreciationManagement.md's own instruction,
            // learned from a real production bug in the Budget then Fixed Asset sprints): every owned
            // collection with a client-generated Guid key MUST call ValueGeneratedNever(), or EF Core
            // silently treats the Id as store-generated and never persists the caller-supplied value.
            period.Property(p => p.Id).ValueGeneratedNever();

            period.Property(p => p.PeriodNumber).IsRequired();
            period.Property(p => p.FiscalPeriodId).IsRequired();
            period.Property(p => p.PeriodStartDate).IsRequired();
            period.Property(p => p.PeriodEndDate);
            period.Property(p => p.DepreciationAmount).HasColumnType("decimal(18,4)").IsRequired();
            period.Property(p => p.AccumulatedDepreciationAsOf).HasColumnType("decimal(18,4)").IsRequired();
            period.Property(p => p.NetBookValueAsOf).HasColumnType("decimal(18,4)").IsRequired();
            period.Property(p => p.ActualUnitsProduced).HasColumnType("decimal(18,4)");
            period.Property(p => p.Status).HasConversion<int>().IsRequired();
            period.Property(p => p.DepreciationRunId);
            period.Property(p => p.VoucherId);
            period.Property(p => p.IsAdjustment).IsRequired();
            period.Property(p => p.AdjustmentReason).HasMaxLength(1000);

            period.HasIndex("DepreciationScheduleId").HasDatabaseName("IX_DepreciationSchedulePeriod_DepreciationScheduleId");
            period.HasIndex(p => p.FiscalPeriodId).HasDatabaseName("IX_DepreciationSchedulePeriod_FiscalPeriodId");

            // Business Rule 3: prevents two different Runs from ever posting the same Asset/Period combination
            // - enforced at the database level via a filtered unique index scoped to (DepreciationScheduleId,
            // FiscalPeriodId), filtered to Posted/Adjusted rows only (SQL Server honors HasFilter; SQLite's own
            // EF provider does not, so on SQLite this collapses to an unfiltered unique index across ALL
            // Statuses for the same Schedule/FiscalPeriod pair - stricter than production, never weaker, and
            // still catches the common single-process double-post case the integration tests exercise).
            // Security review finding (2026-08-28): an earlier version of this index was
            // (DepreciationRunId, Status), non-unique and not filtered - it enforced nothing and never matched
            // this comment's own claim. A genuine cross-transaction race between two fully-concurrent Runs
            // remains a documented, accepted limitation (see DepreciationManagement.md's own Risk section) -
            // this index closes the case where the same DbContext/transaction (or a retried call) attempts to
            // persist two Posted/Adjusted rows for the same Schedule/FiscalPeriod, which the application-layer
            // pre-check in DepreciationRunWorkflowOutcomeHandler does not by itself guarantee once persisted.
            period.HasIndex("DepreciationScheduleId", nameof(DepreciationSchedulePeriodAggregate.FiscalPeriodId))
                .IsUnique()
                .HasFilter("[Status] IN (1, 3)")
                .HasDatabaseName("UX_DepreciationSchedulePeriod_Schedule_FiscalPeriod_Posted");
        });
        builder.Navigation(s => s.Periods).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
