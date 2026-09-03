using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RevaluationResultAggregate = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationResult;
using RevaluationRunAggregate = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationRun;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class RevaluationRunConfiguration : IEntityTypeConfiguration<RevaluationRunAggregate>
{
    public void Configure(EntityTypeBuilder<RevaluationRunAggregate> builder)
    {
        builder.ToTable("RevaluationRun");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.CompanyId).IsRequired();
        builder.Property(r => r.RunNumber).HasMaxLength(50).IsRequired();
        builder.Property(r => r.DifferenceType).HasConversion<int>().IsRequired();
        builder.Property(r => r.FiscalPeriodId).IsRequired();
        builder.Property(r => r.RevaluationDate).IsRequired();
        builder.Property(r => r.ScopeType).HasConversion<int>().IsRequired();
        builder.Property(r => r.ScopeCurrencyId);
        builder.Property(r => r.ScopeAccountIdsCsv).HasMaxLength(4000);
        builder.Property(r => r.ExchangeGainAccountId).IsRequired();
        builder.Property(r => r.ExchangeLossAccountId).IsRequired();
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();
        builder.Property(r => r.WorkflowInstanceId);
        builder.Property(r => r.VoucherId);
        builder.Property(r => r.ReversalVoucherId);
        builder.Property(r => r.ReversalReason).HasMaxLength(1000);
        builder.Property(r => r.RejectionReason).HasMaxLength(1000);

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.Ignore(r => r.ScopeAccountIds);
        builder.Ignore(r => r.TotalExchangeGain);
        builder.Ignore(r => r.TotalExchangeLoss);

        builder.HasIndex(r => r.TenantId).HasDatabaseName("IX_RevaluationRun_TenantId");
        builder.HasIndex(r => r.CompanyId).HasDatabaseName("IX_RevaluationRun_CompanyId");
        builder.HasIndex(r => r.Status).HasDatabaseName("IX_RevaluationRun_Status");
        builder.HasIndex(r => r.FiscalPeriodId).HasDatabaseName("IX_RevaluationRun_FiscalPeriodId");
        builder.HasIndex(r => r.WorkflowInstanceId).HasDatabaseName("IX_RevaluationRun_WorkflowInstanceId");
        builder.HasIndex(r => new { r.CompanyId, r.RunNumber }).IsUnique().HasDatabaseName("IX_RevaluationRun_CompanyId_RunNumber");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Results, result =>
        {
            result.ToTable("RevaluationResult");
            result.WithOwner().HasForeignKey("RevaluationRunId");
            result.HasKey(res => res.Id);

            // CRITICAL: RevaluationResult.cs's own doc comment flags this exact bug three prior sprints
            // (Budget, Fixed Asset, Depreciation) hit - the Id is already Guid.NewGuid()-generated in the
            // constructor, so it must NOT be treated as store-generated here.
            result.Property(res => res.Id).ValueGeneratedNever();

            result.Property(res => res.RevaluationRunId).IsRequired();
            result.Property(res => res.CompanyId).IsRequired();
            result.Property(res => res.AccountId).IsRequired();
            result.Property(res => res.CurrencyId).IsRequired();
            result.Property(res => res.FiscalPeriodId).IsRequired();
            result.Property(res => res.AccountGroup).HasConversion<int>().IsRequired();
            result.Property(res => res.ForeignCurrencyAmount).HasColumnType("decimal(18,4)").IsRequired();
            result.Property(res => res.PreviousRate).HasColumnType("decimal(18,8)").IsRequired();
            result.Property(res => res.RevaluationRate).HasColumnType("decimal(18,8)").IsRequired();
            result.Property(res => res.CarryingFunctionalAmount).HasColumnType("decimal(18,4)").IsRequired();
            result.Property(res => res.RevaluedFunctionalAmount).HasColumnType("decimal(18,4)").IsRequired();
            result.Property(res => res.ExchangeDifferenceAmount).HasColumnType("decimal(18,4)").IsRequired();
            result.Property(res => res.DifferenceOutcome).HasConversion<int>().IsRequired();
            result.Property(res => res.Outcome).HasConversion<int>().IsRequired();
            result.Property(res => res.SkipReason).HasMaxLength(500);
            result.Property(res => res.FailureReason).HasMaxLength(500);
            result.Property(res => res.SettlementSourceType).HasConversion<int?>();
            result.Property(res => res.SettlementReferenceId);
            result.Property(res => res.VoucherId);
            result.Property(res => res.PostedIdempotencyKey).HasMaxLength(200);

            result.Ignore(res => res.ExpectedIdempotencyKey);

            result.HasIndex("RevaluationRunId").HasDatabaseName("IX_RevaluationResult_RevaluationRunId");
            result.HasIndex(res => res.AccountId).HasDatabaseName("IX_RevaluationResult_AccountId");
            result.HasIndex(res => res.FiscalPeriodId).HasDatabaseName("IX_RevaluationResult_FiscalPeriodId");

            // Idempotency (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, "Idempotency
            // - a real database guarantee"): the real database-level guarantee that the same Account/Period
            // (or the same settlement) is never revalued twice. NULL for every Draft/Skipped/Failed row, set
            // only at the moment a Result becomes Posted.
            //
            // SQL Server honours HasFilter, so only Posted rows participate in the unique constraint. SQLite
            // (the integration-test provider) silently drops HasFilter, but treats NULLs as distinct in a
            // unique index, so every non-Posted row (PostedIdempotencyKey == NULL) is still non-conflicting -
            // the index degrades to exactly the same effective guarantee rather than to a false positive. See
            // the spec's own Idempotency section for the full reasoning behind this single-column design.
            result.HasIndex(res => new { res.CompanyId, res.PostedIdempotencyKey })
                .IsUnique()
                .HasFilter("[PostedIdempotencyKey] IS NOT NULL")
                .HasDatabaseName("UX_RevaluationResult_Company_PostedIdempotencyKey");
        });
        builder.Navigation(r => r.Results).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
