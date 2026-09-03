using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CashAccountAggregate = global::ERP.Modules.Finance.Domain.Cash.CashAccount;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class CashAccountConfiguration : IEntityTypeConfiguration<CashAccountAggregate>
{
    public void Configure(EntityTypeBuilder<CashAccountAggregate> builder)
    {
        builder.ToTable("CashAccount");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.TenantId).IsRequired();
        builder.Property(a => a.CompanyId).IsRequired();
        builder.Property(a => a.AccountCode).HasMaxLength(50).IsRequired();
        builder.Property(a => a.AccountName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.CashAccountType).HasConversion<int>().IsRequired();
        builder.Property(a => a.LinkedGlAccountId).IsRequired();
        builder.Property(a => a.CurrencyId);
        builder.Property(a => a.Custodian).HasMaxLength(200);
        builder.Property(a => a.OpeningBalance).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(a => a.Status).HasConversion<int>().IsRequired();

        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.CreatedBy).IsRequired();
        builder.Property(a => a.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(a => a.TenantId).HasDatabaseName("IX_CashAccount_TenantId");
        builder.HasIndex(a => a.CompanyId).HasDatabaseName("IX_CashAccount_CompanyId");
        builder.HasIndex(a => a.LinkedGlAccountId).HasDatabaseName("IX_CashAccount_LinkedGlAccountId");
        builder.HasIndex(a => new { a.CompanyId, a.AccountCode }).IsUnique().HasDatabaseName("IX_CashAccount_CompanyId_AccountCode");

        builder.HasQueryFilter(a => a.DeletedAt == null);
    }
}
