using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuotationEntity = global::ERP.Modules.Sales.Domain.Quotations.Quotation;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Configurations;

public sealed class QuotationConfiguration : IEntityTypeConfiguration<QuotationEntity>
{
    public void Configure(EntityTypeBuilder<QuotationEntity> builder)
    {
        builder.ToTable("Quotation");
        builder.HasKey(q => q.Id);

        builder.Property(q => q.TenantId).IsRequired();
        builder.Property(q => q.CompanyId).IsRequired();
        builder.Property(q => q.Code).HasMaxLength(50).IsRequired();
        builder.Property(q => q.CustomerId).IsRequired();
        builder.Property(q => q.WarehouseId).IsRequired();
        builder.Property(q => q.CurrencyId).IsRequired();
        builder.Property(q => q.ExchangeRate).HasColumnType("decimal(18,6)").IsRequired();
        builder.Property(q => q.QuotationDate).IsRequired();
        builder.Property(q => q.ExpiryDate).IsRequired();
        builder.Property(q => q.Remark).HasMaxLength(1000);
        builder.Property(q => q.Status).HasConversion<int>().IsRequired();
        builder.Property(q => q.WorkflowInstanceId);

        builder.Property(q => q.CreatedAt).IsRequired();
        builder.Property(q => q.CreatedBy).IsRequired();
        builder.Property(q => q.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(q => new { q.CompanyId, q.Code }).IsUnique().HasDatabaseName("UX_Quotation_Company_Code");
        builder.HasIndex(q => q.TenantId).HasDatabaseName("IX_Quotation_TenantId");
        builder.HasIndex(q => q.CustomerId).HasDatabaseName("IX_Quotation_CustomerId");
        builder.HasIndex(q => q.Status).HasDatabaseName("IX_Quotation_Status");
        builder.HasIndex(q => q.WorkflowInstanceId).HasDatabaseName("IX_Quotation_WorkflowInstanceId");

        builder.HasQueryFilter(q => q.DeletedAt == null);

        builder.OwnsMany(q => q.Lines, line =>
        {
            line.ToTable("QuotationLine");
            line.WithOwner().HasForeignKey("QuotationId");
            line.HasKey(l => l.Id);
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.Quantity).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.DiscountPercentage).HasColumnType("decimal(5,2)").IsRequired();
            line.Property(l => l.LineTotal).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.Remark).HasMaxLength(500);
        });
        builder.Navigation(q => q.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
