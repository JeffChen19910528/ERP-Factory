using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupplierNoteAggregate = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNote;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class SupplierNoteConfiguration : IEntityTypeConfiguration<SupplierNoteAggregate>
{
    public void Configure(EntityTypeBuilder<SupplierNoteAggregate> builder)
    {
        builder.ToTable("SupplierNote");
        builder.HasKey(n => n.Id);

        builder.Property(n => n.TenantId).IsRequired();
        builder.Property(n => n.CompanyId).IsRequired();
        builder.Property(n => n.NoteNumber).HasMaxLength(50).IsRequired();
        builder.Property(n => n.NoteType).HasConversion<int>().IsRequired();
        builder.Property(n => n.SupplierInvoiceId).IsRequired();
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

        builder.HasIndex(n => n.TenantId).HasDatabaseName("IX_SupplierNote_TenantId");
        builder.HasIndex(n => n.CompanyId).HasDatabaseName("IX_SupplierNote_CompanyId");
        builder.HasIndex(n => n.SupplierInvoiceId).HasDatabaseName("IX_SupplierNote_SupplierInvoiceId");
        builder.HasIndex(n => n.Status).HasDatabaseName("IX_SupplierNote_Status");
        builder.HasIndex(n => n.WorkflowInstanceId).HasDatabaseName("IX_SupplierNote_WorkflowInstanceId");
        builder.HasIndex(n => new { n.CompanyId, n.NoteNumber }).IsUnique().HasDatabaseName("IX_SupplierNote_CompanyId_NoteNumber");

        builder.HasQueryFilter(n => n.DeletedAt == null);

        builder.OwnsMany(n => n.Lines, line =>
        {
            line.ToTable("SupplierNoteLine");
            line.WithOwner().HasForeignKey("SupplierNoteId");
            line.HasKey(l => l.Id);

            line.Property(l => l.AccountId).IsRequired();
            line.Property(l => l.Amount).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.Description).HasMaxLength(500);

            line.HasIndex("SupplierNoteId").HasDatabaseName("IX_SupplierNoteLine_SupplierNoteId");
            line.HasIndex(l => l.AccountId).HasDatabaseName("IX_SupplierNoteLine_AccountId");
        });
        builder.Navigation(n => n.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
