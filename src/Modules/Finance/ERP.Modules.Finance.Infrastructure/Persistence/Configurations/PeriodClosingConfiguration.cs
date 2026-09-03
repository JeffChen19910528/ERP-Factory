using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PeriodClosingAggregate = global::ERP.Modules.Finance.Domain.Closing.PeriodClosing;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class PeriodClosingConfiguration : IEntityTypeConfiguration<PeriodClosingAggregate>
{
    public void Configure(EntityTypeBuilder<PeriodClosingAggregate> builder)
    {
        builder.ToTable("PeriodClosing");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.CompanyId).IsRequired();
        builder.Property(p => p.FiscalPeriodId).IsRequired();
        builder.Property(p => p.FiscalYearId).IsRequired();
        builder.Property(p => p.ClosingType).HasConversion<int>().IsRequired();
        builder.Property(p => p.Status).HasConversion<int>().IsRequired();
        builder.Property(p => p.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(p => p.WorkflowInstanceId);
        builder.Property(p => p.RejectionReason).HasMaxLength(1000);

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.CreatedBy).IsRequired();
        builder.Property(p => p.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(p => p.TenantId).HasDatabaseName("IX_PeriodClosing_TenantId");
        builder.HasIndex(p => p.CompanyId).HasDatabaseName("IX_PeriodClosing_CompanyId");
        builder.HasIndex(p => p.FiscalPeriodId).HasDatabaseName("IX_PeriodClosing_FiscalPeriodId");
        builder.HasIndex(p => p.FiscalYearId).HasDatabaseName("IX_PeriodClosing_FiscalYearId");
        builder.HasIndex(p => p.Status).HasDatabaseName("IX_PeriodClosing_Status");
        builder.HasIndex(p => p.WorkflowInstanceId).HasDatabaseName("IX_PeriodClosing_WorkflowInstanceId");

        // Business Rule 2/9 (at most one PendingApproval attempt per Period at a time): a real database-level
        // guarantee, not merely the application-layer HasPendingAttemptAsync pre-check SubmitPeriodClosingCommand
        // also performs - the same "app-layer check alone is not enough under a real concurrent-transaction race"
        // lesson the Depreciation sprint's own security review already surfaced and fixed for
        // DepreciationSchedulePeriod (see its own UX_DepreciationSchedulePeriod_Schedule_FiscalPeriod_Posted
        // index). SQL Server honors the filter; SQLite's own EF provider does not, so on SQLite this collapses to
        // an unfiltered unique index on FiscalPeriodId alone - stricter than production, never weaker.
        builder.HasIndex(p => p.FiscalPeriodId)
            .IsUnique()
            .HasFilter("[Status] = 1")
            .HasDatabaseName("UX_PeriodClosing_FiscalPeriod_PendingApproval");

        builder.HasQueryFilter(p => p.DeletedAt == null);

        builder.OwnsMany(p => p.Checklist, checklist =>
        {
            checklist.ToTable("ClosingChecklistItem");
            checklist.WithOwner().HasForeignKey("PeriodClosingId");
            checklist.HasKey(i => i.Id);
            checklist.Property(i => i.Id).ValueGeneratedNever();

            checklist.Property(i => i.ItemType).HasConversion<int>().IsRequired();
            checklist.Property(i => i.Result).HasConversion<int>().IsRequired();
            checklist.Property(i => i.Detail).HasMaxLength(1000).IsRequired();
            checklist.Property(i => i.OverrideJustification).HasMaxLength(1000);

            checklist.HasIndex("PeriodClosingId").HasDatabaseName("IX_ClosingChecklistItem_PeriodClosingId");
        });
        builder.Navigation(p => p.Checklist).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
