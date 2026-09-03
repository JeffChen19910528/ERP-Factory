using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using JournalEntryAggregate = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntry;
using JournalEntryType = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntryType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class JournalEntryConfiguration : IEntityTypeConfiguration<JournalEntryAggregate>
{
    public void Configure(EntityTypeBuilder<JournalEntryAggregate> builder)
    {
        builder.ToTable("JournalEntry");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.TenantId).IsRequired();
        builder.Property(e => e.CompanyId).IsRequired();
        builder.Property(e => e.FiscalPeriodId).IsRequired();
        builder.Property(e => e.PostingDate).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(1000).IsRequired();
        builder.Property(e => e.SourceReferenceType).HasMaxLength(200);
        builder.Property(e => e.SourceReferenceId);
        builder.Property(e => e.Status).HasConversion<int>().IsRequired();
        builder.Property(e => e.JournalType).HasConversion<int>().IsRequired().HasDefaultValue(JournalEntryType.General);

        builder.Property(e => e.CreatedAt).IsRequired();
        builder.Property(e => e.CreatedBy).IsRequired();
        builder.Property(e => e.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(e => e.TenantId).HasDatabaseName("IX_JournalEntry_TenantId");
        builder.HasIndex(e => e.CompanyId).HasDatabaseName("IX_JournalEntry_CompanyId");
        builder.HasIndex(e => e.FiscalPeriodId).HasDatabaseName("IX_JournalEntry_FiscalPeriodId");
        builder.HasIndex(e => e.Status).HasDatabaseName("IX_JournalEntry_Status");
        builder.HasIndex(e => e.JournalType).HasDatabaseName("IX_JournalEntry_JournalType");
        builder.HasIndex(e => new { e.SourceReferenceType, e.SourceReferenceId }).HasDatabaseName("IX_JournalEntry_SourceReference");

        builder.HasQueryFilter(e => e.DeletedAt == null);

        builder.OwnsMany(e => e.Lines, line =>
        {
            line.ToTable("JournalEntryLine");
            line.WithOwner().HasForeignKey("JournalEntryId");
            line.HasKey(l => l.Id);

            line.Property(l => l.AccountId).IsRequired();
            line.Property(l => l.DebitAmount).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.CreditAmount).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.CurrencyId);
            line.Property(l => l.Description).HasMaxLength(500);

            line.HasIndex("JournalEntryId").HasDatabaseName("IX_JournalEntryLine_JournalEntryId");
            line.HasIndex(l => l.AccountId).HasDatabaseName("IX_JournalEntryLine_AccountId");
        });
        builder.Navigation(e => e.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
