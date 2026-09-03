using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BankReconciliationAggregate = global::ERP.Modules.Finance.Domain.Bank.BankReconciliation;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class BankReconciliationConfiguration : IEntityTypeConfiguration<BankReconciliationAggregate>
{
    public void Configure(EntityTypeBuilder<BankReconciliationAggregate> builder)
    {
        builder.ToTable("BankReconciliation");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.CompanyId).IsRequired();
        builder.Property(r => r.BankAccountId).IsRequired();
        builder.Property(r => r.StatementId).IsRequired();
        builder.Property(r => r.OpeningBalance).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(r => r.StatementBalance).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(r => r.TenantId).HasDatabaseName("IX_BankReconciliation_TenantId");
        builder.HasIndex(r => r.CompanyId).HasDatabaseName("IX_BankReconciliation_CompanyId");
        builder.HasIndex(r => r.BankAccountId).HasDatabaseName("IX_BankReconciliation_BankAccountId");
        builder.HasIndex(r => r.StatementId).HasDatabaseName("IX_BankReconciliation_StatementId");
        builder.HasIndex(r => r.Status).HasDatabaseName("IX_BankReconciliation_Status");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Lines, line =>
        {
            line.ToTable("BankReconciliationLine");
            line.WithOwner().HasForeignKey("BankReconciliationId");
            line.HasKey(l => l.Id);

            line.Property(l => l.BankStatementLineId).IsRequired();
            line.Property(l => l.BankTransactionId);
            line.Property(l => l.MatchType).HasConversion<int?>();
            line.Property(l => l.Cleared).IsRequired();

            line.HasIndex("BankReconciliationId").HasDatabaseName("IX_BankReconciliationLine_BankReconciliationId");
            line.HasIndex(l => l.BankStatementLineId).HasDatabaseName("IX_BankReconciliationLine_BankStatementLineId");
            line.HasIndex(l => l.BankTransactionId).HasDatabaseName("IX_BankReconciliationLine_BankTransactionId");
        });
        builder.Navigation(r => r.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
