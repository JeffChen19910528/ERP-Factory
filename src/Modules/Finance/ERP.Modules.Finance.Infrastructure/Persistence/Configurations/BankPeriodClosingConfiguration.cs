using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BankPeriodClosingAggregate = global::ERP.Modules.Finance.Domain.Bank.BankPeriodClosing;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class BankPeriodClosingConfiguration : IEntityTypeConfiguration<BankPeriodClosingAggregate>
{
    public void Configure(EntityTypeBuilder<BankPeriodClosingAggregate> builder)
    {
        builder.ToTable("BankPeriodClosing");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.CompanyId).IsRequired();
        builder.Property(c => c.BankAccountId).IsRequired();
        builder.Property(c => c.FiscalPeriodId).IsRequired();
        builder.Property(c => c.ClosingBalance).HasColumnType("decimal(18,4)").IsRequired();

        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.CreatedBy).IsRequired();
        builder.Property(c => c.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(c => c.TenantId).HasDatabaseName("IX_BankPeriodClosing_TenantId");
        builder.HasIndex(c => c.CompanyId).HasDatabaseName("IX_BankPeriodClosing_CompanyId");
        builder.HasIndex(c => new { c.CompanyId, c.BankAccountId, c.FiscalPeriodId }).IsUnique()
            .HasDatabaseName("IX_BankPeriodClosing_CompanyId_BankAccountId_FiscalPeriodId");

        builder.HasQueryFilter(c => c.DeletedAt == null);
    }
}
