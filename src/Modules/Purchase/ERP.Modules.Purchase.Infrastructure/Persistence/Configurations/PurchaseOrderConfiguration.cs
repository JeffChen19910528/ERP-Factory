using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PurchaseOrderEntity = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrder;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Configurations;

public sealed class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrderEntity>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderEntity> builder)
    {
        builder.ToTable("PurchaseOrder");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.TenantId).IsRequired();
        builder.Property(o => o.CompanyId).IsRequired();
        builder.Property(o => o.Code).HasMaxLength(50).IsRequired();
        builder.Property(o => o.SourceSupplierQuotationId);
        builder.Property(o => o.SupplierId).IsRequired();
        builder.Property(o => o.BuyerId).IsRequired();
        builder.Property(o => o.BuyerName).HasMaxLength(200).IsRequired();
        builder.Property(o => o.PreviousPurchaseOrderId);
        builder.Property(o => o.CurrencyId).IsRequired();
        builder.Property(o => o.ExchangeRate).HasColumnType("decimal(18,8)").IsRequired();
        builder.Property(o => o.ExpectedDeliveryDate).IsRequired();
        builder.Property(o => o.Incoterms).HasMaxLength(100);
        builder.Property(o => o.PaymentTerms).HasMaxLength(100);
        builder.Property(o => o.Remark).HasMaxLength(1000);
        builder.Property(o => o.Status).HasConversion<int>().IsRequired();
        builder.Property(o => o.WorkflowInstanceId);

        builder.Property(o => o.CreatedAt).IsRequired();
        builder.Property(o => o.CreatedBy).IsRequired();
        builder.Property(o => o.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(o => new { o.CompanyId, o.Code }).IsUnique().HasDatabaseName("UX_PurchaseOrder_Company_Code");
        builder.HasIndex(o => o.TenantId).HasDatabaseName("IX_PurchaseOrder_TenantId");
        builder.HasIndex(o => o.SourceSupplierQuotationId).HasDatabaseName("IX_PurchaseOrder_SourceSupplierQuotationId");
        builder.HasIndex(o => o.SupplierId).HasDatabaseName("IX_PurchaseOrder_SupplierId");
        builder.HasIndex(o => o.Status).HasDatabaseName("IX_PurchaseOrder_Status");
        builder.HasIndex(o => o.ExpectedDeliveryDate).HasDatabaseName("IX_PurchaseOrder_ExpectedDeliveryDate");
        builder.HasIndex(o => o.PreviousPurchaseOrderId).HasDatabaseName("IX_PurchaseOrder_PreviousPurchaseOrderId");
        builder.HasIndex(o => o.WorkflowInstanceId).HasDatabaseName("IX_PurchaseOrder_WorkflowInstanceId");

        builder.HasQueryFilter(o => o.DeletedAt == null);

        builder.OwnsMany(o => o.Lines, line =>
        {
            line.ToTable("PurchaseOrderLine");
            line.WithOwner().HasForeignKey("PurchaseOrderId");
            line.HasKey(l => l.Id);
            line.Property(l => l.SourceSupplierQuotationLineId);
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.WarehouseId).IsRequired();
            line.Property(l => l.Quantity).HasColumnType("decimal(18,6)").IsRequired();
            line.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.DiscountPercentage).HasColumnType("decimal(5,2)").IsRequired();
            line.Property(l => l.TaxProfileId);
            line.Property(l => l.LineTotal).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.ReceivedQuantity).HasColumnType("decimal(18,6)").IsRequired();

            // Access path GetOrderedQuantityAsync's own GROUP BY depends on directly - without it, that
            // query degrades to a table scan as PurchaseOrder/PurchaseOrderLine grow (database-standard.md).
            line.HasIndex(l => l.SourceSupplierQuotationLineId).HasDatabaseName("IX_PurchaseOrderLine_SourceSupplierQuotationLineId");
        });
        builder.Navigation(o => o.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
