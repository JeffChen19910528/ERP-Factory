using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using LedgerBalanceAggregate = global::ERP.Modules.Finance.Domain.LedgerBalances.LedgerBalance;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class LedgerBalanceConfiguration : IEntityTypeConfiguration<LedgerBalanceAggregate>
{
    public void Configure(EntityTypeBuilder<LedgerBalanceAggregate> builder)
    {
        builder.ToTable("LedgerBalance");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.TenantId).IsRequired();
        builder.Property(b => b.CompanyId).IsRequired();
        builder.Property(b => b.AccountId).IsRequired();
        builder.Property(b => b.FiscalPeriodId).IsRequired();
        builder.Property(b => b.OpeningBalance).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(b => b.PeriodDebitTotal).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(b => b.PeriodCreditTotal).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(b => b.ClosingBalance).HasColumnType("decimal(18,4)").IsRequired();

        builder.Property(b => b.CreatedAt).IsRequired();
        builder.Property(b => b.CreatedBy).IsRequired();
        builder.Property(b => b.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(b => new { b.CompanyId, b.AccountId, b.FiscalPeriodId }).IsUnique().HasDatabaseName("UX_LedgerBalance_Company_Account_Period");
        builder.HasIndex(b => b.TenantId).HasDatabaseName("IX_LedgerBalance_TenantId");
        builder.HasIndex(b => b.FiscalPeriodId).HasDatabaseName("IX_LedgerBalance_FiscalPeriodId");

        builder.HasQueryFilter(b => b.DeletedAt == null);
    }
}
