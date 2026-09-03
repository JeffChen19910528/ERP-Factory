using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BankStatementAggregate = global::ERP.Modules.Finance.Domain.Bank.BankStatement;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class BankStatementConfiguration : IEntityTypeConfiguration<BankStatementAggregate>
{
    public void Configure(EntityTypeBuilder<BankStatementAggregate> builder)
    {
        builder.ToTable("BankStatement");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.CompanyId).IsRequired();
        builder.Property(s => s.BankAccountId).IsRequired();
        builder.Property(s => s.StatementDate).IsRequired();
        builder.Property(s => s.PeriodStartDate).IsRequired();
        builder.Property(s => s.PeriodEndDate).IsRequired();
        builder.Property(s => s.OpeningBalance).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(s => s.ClosingBalance).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(s => s.ImportSourceHash).HasMaxLength(64).IsRequired();
        builder.Property(s => s.ImportedFileName).HasMaxLength(260).IsRequired();
        builder.Property(s => s.Status).HasConversion<int>().IsRequired();

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.CreatedBy).IsRequired();
        builder.Property(s => s.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(s => s.TenantId).HasDatabaseName("IX_BankStatement_TenantId");
        builder.HasIndex(s => s.CompanyId).HasDatabaseName("IX_BankStatement_CompanyId");
        builder.HasIndex(s => s.BankAccountId).HasDatabaseName("IX_BankStatement_BankAccountId");
        builder.HasIndex(s => new { s.CompanyId, s.BankAccountId, s.ImportSourceHash }).IsUnique()
            .HasDatabaseName("IX_BankStatement_CompanyId_BankAccountId_ImportSourceHash");

        builder.HasQueryFilter(s => s.DeletedAt == null);

        builder.OwnsMany(s => s.Lines, line =>
        {
            line.ToTable("BankStatementLine");
            line.WithOwner().HasForeignKey("BankStatementId");
            line.HasKey(l => l.Id);

            line.Property(l => l.BankStatementId).IsRequired();
            line.Property(l => l.BankAccountId).IsRequired();
            line.Property(l => l.LineDate).IsRequired();
            line.Property(l => l.Description).HasMaxLength(1000).IsRequired();
            line.Property(l => l.Amount).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.ExternalReference).HasMaxLength(200);
            line.Property(l => l.LineHash).HasMaxLength(64).IsRequired();
            line.Property(l => l.MatchedBankTransactionId);
            line.Property(l => l.MatchStatus).HasConversion<int>().IsRequired();

            line.HasIndex("BankStatementId").HasDatabaseName("IX_BankStatementLine_BankStatementId");
            line.HasIndex(l => l.MatchedBankTransactionId).HasDatabaseName("IX_BankStatementLine_MatchedBankTransactionId");
            line.HasIndex(l => new { l.BankAccountId, l.LineHash }).IsUnique().HasDatabaseName("IX_BankStatementLine_BankAccountId_LineHash");
        });
        builder.Navigation(s => s.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
