using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CustomerInvoiceAggregate = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoice;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class CustomerInvoiceConfiguration : IEntityTypeConfiguration<CustomerInvoiceAggregate>
{
    public void Configure(EntityTypeBuilder<CustomerInvoiceAggregate> builder)
    {
        builder.ToTable("CustomerInvoice");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.TenantId).IsRequired();
        builder.Property(i => i.CompanyId).IsRequired();
        builder.Property(i => i.InvoiceNumber).HasMaxLength(50).IsRequired();
        builder.Property(i => i.CustomerId).IsRequired();
        builder.Property(i => i.InvoiceRequestId);
        builder.Property(i => i.ReceivableAccountId).IsRequired();
        builder.Property(i => i.FiscalPeriodId).IsRequired();
        builder.Property(i => i.InvoiceDate).IsRequired();
        builder.Property(i => i.DueDate).IsRequired();
        builder.Property(i => i.Description).HasMaxLength(1000).IsRequired();
        builder.Property(i => i.Status).HasConversion<int>().IsRequired();
        builder.Property(i => i.MatchStatus).HasConversion<int>().IsRequired();
        builder.Property(i => i.WorkflowInstanceId);
        builder.Property(i => i.VoucherId);
        builder.Property(i => i.ReceivedAmount).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(i => i.RejectionReason).HasMaxLength(1000);

        builder.Property(i => i.CreatedAt).IsRequired();
        builder.Property(i => i.CreatedBy).IsRequired();
        builder.Property(i => i.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(i => i.TenantId).HasDatabaseName("IX_CustomerInvoice_TenantId");
        builder.HasIndex(i => i.CompanyId).HasDatabaseName("IX_CustomerInvoice_CompanyId");
        builder.HasIndex(i => i.CustomerId).HasDatabaseName("IX_CustomerInvoice_CustomerId");
        builder.HasIndex(i => i.Status).HasDatabaseName("IX_CustomerInvoice_Status");
        builder.HasIndex(i => i.DueDate).HasDatabaseName("IX_CustomerInvoice_DueDate");
        builder.HasIndex(i => i.WorkflowInstanceId).HasDatabaseName("IX_CustomerInvoice_WorkflowInstanceId");
        builder.HasIndex(i => new { i.CompanyId, i.InvoiceNumber }).IsUnique().HasDatabaseName("IX_CustomerInvoice_CompanyId_InvoiceNumber");

        builder.HasQueryFilter(i => i.DeletedAt == null);

        builder.OwnsMany(i => i.Lines, line =>
        {
            line.ToTable("CustomerInvoiceLine");
            line.WithOwner().HasForeignKey("CustomerInvoiceId");
            line.HasKey(l => l.Id);

            line.Property(l => l.AccountId).IsRequired();
            line.Property(l => l.Amount).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.Description).HasMaxLength(500);
            line.Property(l => l.TaxProfileId);

            line.HasIndex("CustomerInvoiceId").HasDatabaseName("IX_CustomerInvoiceLine_CustomerInvoiceId");
            line.HasIndex(l => l.AccountId).HasDatabaseName("IX_CustomerInvoiceLine_AccountId");
        });
        builder.Navigation(i => i.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
