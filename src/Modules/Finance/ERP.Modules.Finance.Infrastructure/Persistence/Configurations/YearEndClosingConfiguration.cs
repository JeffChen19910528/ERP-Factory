using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YearEndClosingAggregate = global::ERP.Modules.Finance.Domain.Closing.YearEndClosing;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class YearEndClosingConfiguration : IEntityTypeConfiguration<YearEndClosingAggregate>
{
    public void Configure(EntityTypeBuilder<YearEndClosingAggregate> builder)
    {
        builder.ToTable("YearEndClosing");
        builder.HasKey(y => y.Id);

        builder.Property(y => y.TenantId).IsRequired();
        builder.Property(y => y.CompanyId).IsRequired();
        builder.Property(y => y.FiscalYearId).IsRequired();
        builder.Property(y => y.ClosingType).HasConversion<int>().IsRequired();
        builder.Property(y => y.Status).HasConversion<int>().IsRequired();
        builder.Property(y => y.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(y => y.WorkflowInstanceId);
        builder.Property(y => y.RejectionReason).HasMaxLength(1000);

        builder.Property(y => y.CreatedAt).IsRequired();
        builder.Property(y => y.CreatedBy).IsRequired();
        builder.Property(y => y.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(y => y.TenantId).HasDatabaseName("IX_YearEndClosing_TenantId");
        builder.HasIndex(y => y.CompanyId).HasDatabaseName("IX_YearEndClosing_CompanyId");
        builder.HasIndex(y => y.FiscalYearId).HasDatabaseName("IX_YearEndClosing_FiscalYearId");
        builder.HasIndex(y => y.Status).HasDatabaseName("IX_YearEndClosing_Status");
        builder.HasIndex(y => y.WorkflowInstanceId).HasDatabaseName("IX_YearEndClosing_WorkflowInstanceId");

        // Business Rule 2/9 (at most one PendingApproval attempt per Fiscal Year at a time) - a real
        // database-level guarantee alongside SubmitYearEndClosingCommand's own application-layer
        // HasPendingAttemptAsync pre-check, mirroring PeriodClosingConfiguration's own identical fix.
        builder.HasIndex(y => y.FiscalYearId)
            .IsUnique()
            .HasFilter("[Status] = 1")
            .HasDatabaseName("UX_YearEndClosing_FiscalYear_PendingApproval");

        builder.HasQueryFilter(y => y.DeletedAt == null);
    }
}
