using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VoucherAggregate = global::ERP.Modules.Finance.Domain.Vouchers.Voucher;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class VoucherConfiguration : IEntityTypeConfiguration<VoucherAggregate>
{
    public void Configure(EntityTypeBuilder<VoucherAggregate> builder)
    {
        builder.ToTable("Voucher");
        builder.HasKey(v => v.Id);

        builder.Property(v => v.TenantId).IsRequired();
        builder.Property(v => v.CompanyId).IsRequired();
        builder.Property(v => v.VoucherNumber).HasMaxLength(50).IsRequired();
        builder.Property(v => v.VoucherType).HasConversion<int>().IsRequired();
        builder.Property(v => v.FiscalPeriodId).IsRequired();
        builder.Property(v => v.PostingDate).IsRequired();
        builder.Property(v => v.Description).HasMaxLength(1000).IsRequired();
        builder.Property(v => v.SourceReferenceType).HasMaxLength(200);
        builder.Property(v => v.SourceReferenceId);
        builder.Property(v => v.Status).HasConversion<int>().IsRequired();
        builder.Property(v => v.WorkflowInstanceId);
        builder.Property(v => v.JournalEntryId);
        builder.Property(v => v.RejectionReason).HasMaxLength(1000);

        builder.Property(v => v.CreatedAt).IsRequired();
        builder.Property(v => v.CreatedBy).IsRequired();
        builder.Property(v => v.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(v => v.TenantId).HasDatabaseName("IX_Voucher_TenantId");
        builder.HasIndex(v => v.CompanyId).HasDatabaseName("IX_Voucher_CompanyId");
        builder.HasIndex(v => v.FiscalPeriodId).HasDatabaseName("IX_Voucher_FiscalPeriodId");
        builder.HasIndex(v => v.Status).HasDatabaseName("IX_Voucher_Status");
        builder.HasIndex(v => v.WorkflowInstanceId).HasDatabaseName("IX_Voucher_WorkflowInstanceId");
        builder.HasIndex(v => new { v.CompanyId, v.VoucherNumber }).IsUnique().HasDatabaseName("IX_Voucher_CompanyId_VoucherNumber");

        builder.HasQueryFilter(v => v.DeletedAt == null);

        builder.OwnsMany(v => v.Lines, line =>
        {
            line.ToTable("VoucherLine");
            line.WithOwner().HasForeignKey("VoucherId");
            line.HasKey(l => l.Id);

            line.Property(l => l.AccountId).IsRequired();
            line.Property(l => l.DebitAmount).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.CreditAmount).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.CurrencyId);
            line.Property(l => l.Description).HasMaxLength(500);

            line.HasIndex("VoucherId").HasDatabaseName("IX_VoucherLine_VoucherId");
            line.HasIndex(l => l.AccountId).HasDatabaseName("IX_VoucherLine_AccountId");
        });
        builder.Navigation(v => v.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
