using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CustomerNoteAggregate = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNote;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class CustomerNoteConfiguration : IEntityTypeConfiguration<CustomerNoteAggregate>
{
    public void Configure(EntityTypeBuilder<CustomerNoteAggregate> builder)
    {
        builder.ToTable("CustomerNote");
        builder.HasKey(n => n.Id);

        builder.Property(n => n.TenantId).IsRequired();
        builder.Property(n => n.CompanyId).IsRequired();
        builder.Property(n => n.NoteNumber).HasMaxLength(50).IsRequired();
        builder.Property(n => n.NoteType).HasConversion<int>().IsRequired();
        builder.Property(n => n.CustomerInvoiceId).IsRequired();
        builder.Property(n => n.FiscalPeriodId).IsRequired();
        builder.Property(n => n.PostingDate).IsRequired();
        builder.Property(n => n.Description).HasMaxLength(1000).IsRequired();
        builder.Property(n => n.Status).HasConversion<int>().IsRequired();
        builder.Property(n => n.WorkflowInstanceId);
        builder.Property(n => n.VoucherId);
        builder.Property(n => n.RejectionReason).HasMaxLength(1000);

        builder.Property(n => n.CreatedAt).IsRequired();
        builder.Property(n => n.CreatedBy).IsRequired();
        builder.Property(n => n.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(n => n.TenantId).HasDatabaseName("IX_CustomerNote_TenantId");
        builder.HasIndex(n => n.CompanyId).HasDatabaseName("IX_CustomerNote_CompanyId");
        builder.HasIndex(n => n.CustomerInvoiceId).HasDatabaseName("IX_CustomerNote_CustomerInvoiceId");
        builder.HasIndex(n => n.Status).HasDatabaseName("IX_CustomerNote_Status");
        builder.HasIndex(n => n.WorkflowInstanceId).HasDatabaseName("IX_CustomerNote_WorkflowInstanceId");
        builder.HasIndex(n => new { n.CompanyId, n.NoteNumber }).IsUnique().HasDatabaseName("IX_CustomerNote_CompanyId_NoteNumber");

        builder.HasQueryFilter(n => n.DeletedAt == null);

        builder.OwnsMany(n => n.Lines, line =>
        {
            line.ToTable("CustomerNoteLine");
            line.WithOwner().HasForeignKey("CustomerNoteId");
            line.HasKey(l => l.Id);

            line.Property(l => l.AccountId).IsRequired();
            line.Property(l => l.Amount).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.Description).HasMaxLength(500);

            line.HasIndex("CustomerNoteId").HasDatabaseName("IX_CustomerNoteLine_CustomerNoteId");
            line.HasIndex(l => l.AccountId).HasDatabaseName("IX_CustomerNoteLine_AccountId");
        });
        builder.Navigation(n => n.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
