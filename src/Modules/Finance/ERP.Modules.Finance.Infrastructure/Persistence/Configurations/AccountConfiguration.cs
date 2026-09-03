using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class AccountConfiguration : IEntityTypeConfiguration<AccountAggregate>
{
    public void Configure(EntityTypeBuilder<AccountAggregate> builder)
    {
        builder.ToTable("Account");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.TenantId).IsRequired();
        builder.Property(a => a.CompanyId).IsRequired();
        builder.Property(a => a.AccountCode).HasMaxLength(50).IsRequired();
        builder.Property(a => a.AccountName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.AccountGroup).HasConversion<int>().IsRequired();
        builder.Property(a => a.AccountCategory).HasConversion<int>().IsRequired();
        builder.Property(a => a.AccountType).HasConversion<int>().IsRequired();
        builder.Property(a => a.ParentAccountId);
        builder.Property(a => a.IsPostingAllowed).IsRequired();
        builder.Property(a => a.CurrencyId);
        builder.Property(a => a.Status).HasConversion<int>().IsRequired();
        builder.Property(a => a.EffectiveDate).IsRequired();
        builder.Property(a => a.ClosingDate);
        builder.Property(a => a.Remark).HasMaxLength(1000);

        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.CreatedBy).IsRequired();
        builder.Property(a => a.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(a => new { a.CompanyId, a.AccountCode }).IsUnique().HasDatabaseName("UX_Account_Company_Code");
        builder.HasIndex(a => a.TenantId).HasDatabaseName("IX_Account_TenantId");
        builder.HasIndex(a => a.CompanyId).HasDatabaseName("IX_Account_CompanyId");
        builder.HasIndex(a => a.ParentAccountId).HasDatabaseName("IX_Account_ParentAccountId");
        builder.HasIndex(a => a.AccountGroup).HasDatabaseName("IX_Account_AccountGroup");
        builder.HasIndex(a => a.Status).HasDatabaseName("IX_Account_Status");

        builder.HasQueryFilter(a => a.DeletedAt == null);
    }
}
