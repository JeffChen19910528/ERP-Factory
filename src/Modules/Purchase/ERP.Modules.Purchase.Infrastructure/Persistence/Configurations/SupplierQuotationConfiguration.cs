using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupplierQuotationEntity = global::ERP.Modules.Purchase.Domain.SupplierQuotations.SupplierQuotation;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Configurations;

public sealed class SupplierQuotationConfiguration : IEntityTypeConfiguration<SupplierQuotationEntity>
{
    public void Configure(EntityTypeBuilder<SupplierQuotationEntity> builder)
    {
        builder.ToTable("SupplierQuotation");
        builder.HasKey(q => q.Id);

        builder.Property(q => q.TenantId).IsRequired();
        builder.Property(q => q.CompanyId).IsRequired();
        builder.Property(q => q.Code).HasMaxLength(50).IsRequired();
        builder.Property(q => q.RfqId).IsRequired();
        builder.Property(q => q.SupplierId).IsRequired();
        builder.Property(q => q.PreviousSupplierQuotationId);
        builder.Property(q => q.CurrencyId).IsRequired();
        builder.Property(q => q.ExchangeRate).HasColumnType("decimal(18,8)").IsRequired();
        builder.Property(q => q.ValidUntil).IsRequired();
        builder.Property(q => q.DeliveryLeadTimeDays).IsRequired();
        builder.Property(q => q.Incoterms).HasMaxLength(100);
        builder.Property(q => q.PaymentTerms).HasMaxLength(100);
        builder.Property(q => q.Remark).HasMaxLength(1000);
        builder.Property(q => q.Status).HasConversion<int>().IsRequired();
        builder.Property(q => q.WorkflowInstanceId);

        builder.Property(q => q.CreatedAt).IsRequired();
        builder.Property(q => q.CreatedBy).IsRequired();
        builder.Property(q => q.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(q => new { q.CompanyId, q.Code }).IsUnique().HasDatabaseName("UX_SupplierQuotation_Company_Code");
        builder.HasIndex(q => q.TenantId).HasDatabaseName("IX_SupplierQuotation_TenantId");
        builder.HasIndex(q => q.RfqId).HasDatabaseName("IX_SupplierQuotation_RfqId");
        builder.HasIndex(q => q.SupplierId).HasDatabaseName("IX_SupplierQuotation_SupplierId");
        builder.HasIndex(q => q.Status).HasDatabaseName("IX_SupplierQuotation_Status");
        builder.HasIndex(q => q.ValidUntil).HasDatabaseName("IX_SupplierQuotation_ValidUntil");
        builder.HasIndex(q => q.PreviousSupplierQuotationId).HasDatabaseName("IX_SupplierQuotation_PreviousSupplierQuotationId");
        builder.HasIndex(q => q.WorkflowInstanceId).HasDatabaseName("IX_SupplierQuotation_WorkflowInstanceId");

        builder.HasQueryFilter(q => q.DeletedAt == null);

        builder.OwnsMany(q => q.Lines, line =>
        {
            line.ToTable("SupplierQuotationLine");
            line.WithOwner().HasForeignKey("SupplierQuotationId");
            line.HasKey(l => l.Id);
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.Quantity).HasColumnType("decimal(18,6)").IsRequired();
            line.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.DiscountPercentage).HasColumnType("decimal(5,2)").IsRequired();
            line.Property(l => l.TaxProfileId);
            line.Property(l => l.LineTotal).HasColumnType("decimal(18,4)").IsRequired();
        });
        builder.Navigation(q => q.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
