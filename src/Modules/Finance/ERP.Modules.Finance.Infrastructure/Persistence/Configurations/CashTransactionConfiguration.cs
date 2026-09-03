using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CashTransactionAggregate = global::ERP.Modules.Finance.Domain.Cash.CashTransaction;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class CashTransactionConfiguration : IEntityTypeConfiguration<CashTransactionAggregate>
{
    public void Configure(EntityTypeBuilder<CashTransactionAggregate> builder)
    {
        builder.ToTable("CashTransaction");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TenantId).IsRequired();
        builder.Property(t => t.CompanyId).IsRequired();
        builder.Property(t => t.TransactionNumber).HasMaxLength(50).IsRequired();
        builder.Property(t => t.CashAccountId).IsRequired();
        builder.Property(t => t.TransactionType).HasConversion<int>().IsRequired();
        builder.Property(t => t.Amount).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(t => t.TransactionDate).IsRequired();
        builder.Property(t => t.FiscalPeriodId).IsRequired();
        builder.Property(t => t.Description).HasMaxLength(1000).IsRequired();
        builder.Property(t => t.CounterpartAccountId).IsRequired();
        builder.Property(t => t.CounterpartCashAccountId);
        builder.Property(t => t.TransferGroupId);
        builder.Property(t => t.SourceReferenceType).HasMaxLength(200);
        builder.Property(t => t.SourceReferenceId);
        builder.Property(t => t.Status).HasConversion<int>().IsRequired();
        builder.Property(t => t.WorkflowInstanceId);
        builder.Property(t => t.VoucherId);
        builder.Property(t => t.RejectionReason).HasMaxLength(1000);
        builder.Property(t => t.CashReconciliationId);
        builder.Property(t => t.IsIncrease).IsRequired();

        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.CreatedBy).IsRequired();
        builder.Property(t => t.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(t => t.TenantId).HasDatabaseName("IX_CashTransaction_TenantId");
        builder.HasIndex(t => t.CompanyId).HasDatabaseName("IX_CashTransaction_CompanyId");
        builder.HasIndex(t => t.CashAccountId).HasDatabaseName("IX_CashTransaction_CashAccountId");
        builder.HasIndex(t => t.Status).HasDatabaseName("IX_CashTransaction_Status");
        builder.HasIndex(t => t.WorkflowInstanceId).HasDatabaseName("IX_CashTransaction_WorkflowInstanceId");
        builder.HasIndex(t => t.TransferGroupId).HasDatabaseName("IX_CashTransaction_TransferGroupId");
        builder.HasIndex(t => t.CashReconciliationId).HasDatabaseName("IX_CashTransaction_CashReconciliationId");
        builder.HasIndex(t => new { t.CompanyId, t.TransactionNumber }).IsUnique().HasDatabaseName("IX_CashTransaction_CompanyId_TransactionNumber");

        builder.HasQueryFilter(t => t.DeletedAt == null);
    }
}
