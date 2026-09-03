using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BankAccountAggregate = global::ERP.Modules.Finance.Domain.Bank.BankAccount;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class BankAccountConfiguration : IEntityTypeConfiguration<BankAccountAggregate>
{
    public void Configure(EntityTypeBuilder<BankAccountAggregate> builder)
    {
        builder.ToTable("BankAccount");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.TenantId).IsRequired();
        builder.Property(a => a.CompanyId).IsRequired();
        builder.Property(a => a.AccountCode).HasMaxLength(50).IsRequired();
        builder.Property(a => a.AccountName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.BankName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.BranchName).HasMaxLength(200);
        builder.Property(a => a.AccountNumber).HasMaxLength(100).IsRequired();
        builder.Property(a => a.Iban).HasMaxLength(50);
        builder.Property(a => a.SwiftCode).HasMaxLength(20);
        builder.Property(a => a.LinkedGlAccountId).IsRequired();
        builder.Property(a => a.CurrencyId);
        builder.Property(a => a.OpeningBalance).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(a => a.OpeningBalanceDate).IsRequired();
        builder.Property(a => a.Status).HasConversion<int>().IsRequired();

        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.CreatedBy).IsRequired();
        builder.Property(a => a.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(a => a.TenantId).HasDatabaseName("IX_BankAccount_TenantId");
        builder.HasIndex(a => a.CompanyId).HasDatabaseName("IX_BankAccount_CompanyId");
        builder.HasIndex(a => a.LinkedGlAccountId).HasDatabaseName("IX_BankAccount_LinkedGlAccountId");
        builder.HasIndex(a => new { a.CompanyId, a.AccountCode }).IsUnique().HasDatabaseName("IX_BankAccount_CompanyId_AccountCode");

        builder.HasQueryFilter(a => a.DeletedAt == null);
    }
}
