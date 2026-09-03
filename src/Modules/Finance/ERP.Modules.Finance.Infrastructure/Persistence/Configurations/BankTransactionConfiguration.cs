using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BankTransactionAggregate = global::ERP.Modules.Finance.Domain.Bank.BankTransaction;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class BankTransactionConfiguration : IEntityTypeConfiguration<BankTransactionAggregate>
{
    public void Configure(EntityTypeBuilder<BankTransactionAggregate> builder)
    {
        builder.ToTable("BankTransaction");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TenantId).IsRequired();
        builder.Property(t => t.CompanyId).IsRequired();
        builder.Property(t => t.TransactionNumber).HasMaxLength(50).IsRequired();
        builder.Property(t => t.BankAccountId).IsRequired();
        builder.Property(t => t.TransactionType).HasConversion<int>().IsRequired();
        builder.Property(t => t.Amount).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(t => t.TransactionDate).IsRequired();
        builder.Property(t => t.FiscalPeriodId).IsRequired();
        builder.Property(t => t.Description).HasMaxLength(1000).IsRequired();
        builder.Property(t => t.CounterpartAccountId).IsRequired();
        builder.Property(t => t.CounterpartBankAccountId);
        builder.Property(t => t.TransferGroupId);
        builder.Property(t => t.SourceReferenceType).HasMaxLength(200);
        builder.Property(t => t.SourceReferenceId);
        builder.Property(t => t.Status).HasConversion<int>().IsRequired();
        builder.Property(t => t.WorkflowInstanceId);
        builder.Property(t => t.VoucherId);
        builder.Property(t => t.RejectionReason).HasMaxLength(1000);
        builder.Property(t => t.BankStatementLineId);
        builder.Property(t => t.IsIncrease).IsRequired();

        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.CreatedBy).IsRequired();
        builder.Property(t => t.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(t => t.TenantId).HasDatabaseName("IX_BankTransaction_TenantId");
        builder.HasIndex(t => t.CompanyId).HasDatabaseName("IX_BankTransaction_CompanyId");
        builder.HasIndex(t => t.BankAccountId).HasDatabaseName("IX_BankTransaction_BankAccountId");
        builder.HasIndex(t => t.Status).HasDatabaseName("IX_BankTransaction_Status");
        builder.HasIndex(t => t.WorkflowInstanceId).HasDatabaseName("IX_BankTransaction_WorkflowInstanceId");
        builder.HasIndex(t => t.TransferGroupId).HasDatabaseName("IX_BankTransaction_TransferGroupId");
        builder.HasIndex(t => t.BankStatementLineId).HasDatabaseName("IX_BankTransaction_BankStatementLineId");
        builder.HasIndex(t => new { t.CompanyId, t.TransactionNumber }).IsUnique().HasDatabaseName("IX_BankTransaction_CompanyId_TransactionNumber");

        builder.HasQueryFilter(t => t.DeletedAt == null);
    }
}
