using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CashReconciliationAggregate = global::ERP.Modules.Finance.Domain.Cash.CashReconciliation;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class CashReconciliationConfiguration : IEntityTypeConfiguration<CashReconciliationAggregate>
{
    public void Configure(EntityTypeBuilder<CashReconciliationAggregate> builder)
    {
        builder.ToTable("CashReconciliation");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.CompanyId).IsRequired();
        builder.Property(r => r.CashAccountId).IsRequired();
        builder.Property(r => r.StatementDate).IsRequired();
        builder.Property(r => r.OpeningBalance).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(r => r.StatementBalance).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(r => r.TenantId).HasDatabaseName("IX_CashReconciliation_TenantId");
        builder.HasIndex(r => r.CompanyId).HasDatabaseName("IX_CashReconciliation_CompanyId");
        builder.HasIndex(r => r.CashAccountId).HasDatabaseName("IX_CashReconciliation_CashAccountId");
        builder.HasIndex(r => r.Status).HasDatabaseName("IX_CashReconciliation_Status");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Lines, line =>
        {
            line.ToTable("CashReconciliationLine");
            line.WithOwner().HasForeignKey("CashReconciliationId");
            line.HasKey(l => l.Id);

            line.Property(l => l.CashTransactionId).IsRequired();
            line.Property(l => l.SignedAmount).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.Cleared).IsRequired();

            line.HasIndex("CashReconciliationId").HasDatabaseName("IX_CashReconciliationLine_CashReconciliationId");
            line.HasIndex(l => l.CashTransactionId).HasDatabaseName("IX_CashReconciliationLine_CashTransactionId");
        });
        builder.Navigation(r => r.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
