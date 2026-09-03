using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupplierInvoiceAggregate = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoice;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class SupplierInvoiceConfiguration : IEntityTypeConfiguration<SupplierInvoiceAggregate>
{
    public void Configure(EntityTypeBuilder<SupplierInvoiceAggregate> builder)
    {
        builder.ToTable("SupplierInvoice");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.TenantId).IsRequired();
        builder.Property(i => i.CompanyId).IsRequired();
        builder.Property(i => i.InvoiceNumber).HasMaxLength(50).IsRequired();
        builder.Property(i => i.SupplierId).IsRequired();
        builder.Property(i => i.PurchaseOrderId);
        builder.Property(i => i.GoodsReceiptId);
        builder.Property(i => i.PayableAccountId).IsRequired();
        builder.Property(i => i.FiscalPeriodId).IsRequired();
        builder.Property(i => i.InvoiceDate).IsRequired();
        builder.Property(i => i.DueDate).IsRequired();
        builder.Property(i => i.Description).HasMaxLength(1000).IsRequired();
        builder.Property(i => i.Status).HasConversion<int>().IsRequired();
        builder.Property(i => i.MatchStatus).HasConversion<int>().IsRequired();
        builder.Property(i => i.WorkflowInstanceId);
        builder.Property(i => i.VoucherId);
        builder.Property(i => i.PaidAmount).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(i => i.RejectionReason).HasMaxLength(1000);

        builder.Property(i => i.CreatedAt).IsRequired();
        builder.Property(i => i.CreatedBy).IsRequired();
        builder.Property(i => i.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(i => i.TenantId).HasDatabaseName("IX_SupplierInvoice_TenantId");
        builder.HasIndex(i => i.CompanyId).HasDatabaseName("IX_SupplierInvoice_CompanyId");
        builder.HasIndex(i => i.SupplierId).HasDatabaseName("IX_SupplierInvoice_SupplierId");
        builder.HasIndex(i => i.Status).HasDatabaseName("IX_SupplierInvoice_Status");
        builder.HasIndex(i => i.DueDate).HasDatabaseName("IX_SupplierInvoice_DueDate");
        builder.HasIndex(i => i.WorkflowInstanceId).HasDatabaseName("IX_SupplierInvoice_WorkflowInstanceId");
        builder.HasIndex(i => new { i.CompanyId, i.InvoiceNumber }).IsUnique().HasDatabaseName("IX_SupplierInvoice_CompanyId_InvoiceNumber");

        builder.HasQueryFilter(i => i.DeletedAt == null);

        builder.OwnsMany(i => i.Lines, line =>
        {
            line.ToTable("SupplierInvoiceLine");
            line.WithOwner().HasForeignKey("SupplierInvoiceId");
            line.HasKey(l => l.Id);

            line.Property(l => l.AccountId).IsRequired();
            line.Property(l => l.Amount).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.Description).HasMaxLength(500);
            line.Property(l => l.TaxProfileId);

            line.HasIndex("SupplierInvoiceId").HasDatabaseName("IX_SupplierInvoiceLine_SupplierInvoiceId");
            line.HasIndex(l => l.AccountId).HasDatabaseName("IX_SupplierInvoiceLine_AccountId");
        });
        builder.Navigation(i => i.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
