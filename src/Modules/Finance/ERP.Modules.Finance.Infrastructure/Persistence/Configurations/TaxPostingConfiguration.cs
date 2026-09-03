using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaxPostingAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPosting;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class TaxPostingConfiguration : IEntityTypeConfiguration<TaxPostingAggregate>
{
    public void Configure(EntityTypeBuilder<TaxPostingAggregate> builder)
    {
        builder.ToTable("TaxPosting");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.CompanyId).IsRequired();
        builder.Property(p => p.PostingNumber).HasMaxLength(50).IsRequired();
        builder.Property(p => p.Direction).HasConversion<int>().IsRequired();
        builder.Property(p => p.SourceReferenceType).HasMaxLength(100).IsRequired();
        builder.Property(p => p.SourceReferenceId).IsRequired();
        builder.Property(p => p.TaxProfileId);
        builder.Property(p => p.TaxRate).HasColumnType("decimal(9,4)").IsRequired();
        builder.Property(p => p.TaxableAmount).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(p => p.TaxAmount).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(p => p.CurrencyId);
        builder.Property(p => p.FiscalPeriodId).IsRequired();
        builder.Property(p => p.PostingDate).IsRequired();
        builder.Property(p => p.TaxAccountId);
        builder.Property(p => p.Status).HasConversion<int>().IsRequired();
        builder.Property(p => p.VoucherId);
        builder.Property(p => p.ReversalVoucherId);
        builder.Property(p => p.ReversalReason).HasMaxLength(1000);
        builder.Property(p => p.SkipReason).HasMaxLength(500);
        builder.Property(p => p.AdjustmentOfTaxPostingId);
        builder.Property(p => p.AdjustmentReason).HasMaxLength(1000);
        builder.Property(p => p.TaxSettlementId);
        builder.Property(p => p.Description).HasMaxLength(1000);
        builder.Property(p => p.PostedIdempotencyKey).HasMaxLength(300);

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.CreatedBy).IsRequired();
        builder.Property(p => p.RowVersion).IsRowVersion().IsRequired(false);

        builder.Ignore(p => p.ExpectedIdempotencyKey);

        builder.HasIndex(p => p.TenantId).HasDatabaseName("IX_TaxPosting_TenantId");
        builder.HasIndex(p => p.CompanyId).HasDatabaseName("IX_TaxPosting_CompanyId");
        builder.HasIndex(p => p.Status).HasDatabaseName("IX_TaxPosting_Status");
        builder.HasIndex(p => p.FiscalPeriodId).HasDatabaseName("IX_TaxPosting_FiscalPeriodId");
        builder.HasIndex(p => new { p.SourceReferenceType, p.SourceReferenceId }).HasDatabaseName("IX_TaxPosting_SourceReference");
        builder.HasIndex(p => p.TaxSettlementId).HasDatabaseName("IX_TaxPosting_TaxSettlementId");
        builder.HasIndex(p => new { p.CompanyId, p.PostingNumber }).IsUnique().HasDatabaseName("IX_TaxPosting_CompanyId_PostingNumber");

        // Idempotency (Business Rule: the same source transaction must never generate duplicate tax
        // postings) - the real database-level guarantee, mirroring
        // UX_RevaluationResult_Company_PostedIdempotencyKey exactly. NULL for every Draft/Skipped/Reversed
        // row, set only at the moment a posting becomes Posted. SQL Server honours HasFilter; SQLite (the
        // integration-test provider) silently drops it but treats NULLs as distinct in a unique index, so the
        // index degrades to the same effective guarantee rather than to a false positive.
        builder.HasIndex(p => new { p.CompanyId, p.PostedIdempotencyKey })
            .IsUnique()
            .HasFilter("[PostedIdempotencyKey] IS NOT NULL")
            .HasDatabaseName("UX_TaxPosting_Company_PostedIdempotencyKey");

        builder.HasQueryFilter(p => p.DeletedAt == null);
    }
}
