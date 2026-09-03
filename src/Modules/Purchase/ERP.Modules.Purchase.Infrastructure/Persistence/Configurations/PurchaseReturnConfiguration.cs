using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PurchaseReturnEntity = global::ERP.Modules.Purchase.Domain.PurchaseReturns.PurchaseReturn;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Configurations;

public sealed class PurchaseReturnConfiguration : IEntityTypeConfiguration<PurchaseReturnEntity>
{
    public void Configure(EntityTypeBuilder<PurchaseReturnEntity> builder)
    {
        builder.ToTable("PurchaseReturn");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.CompanyId).IsRequired();
        builder.Property(r => r.Code).HasMaxLength(50).IsRequired();
        builder.Property(r => r.GoodsReceiptId).IsRequired();
        builder.Property(r => r.PurchaseOrderId).IsRequired();
        builder.Property(r => r.SupplierId).IsRequired();
        builder.Property(r => r.ReturnReason).HasMaxLength(500).IsRequired();
        builder.Property(r => r.ReturnDate).IsRequired();
        builder.Property(r => r.Remark).HasMaxLength(1000);
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();
        builder.Property(r => r.WorkflowInstanceId);

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(r => new { r.CompanyId, r.Code }).IsUnique().HasDatabaseName("UX_PurchaseReturn_Company_Code");
        builder.HasIndex(r => r.TenantId).HasDatabaseName("IX_PurchaseReturn_TenantId");
        builder.HasIndex(r => r.GoodsReceiptId).HasDatabaseName("IX_PurchaseReturn_GoodsReceiptId");
        builder.HasIndex(r => r.PurchaseOrderId).HasDatabaseName("IX_PurchaseReturn_PurchaseOrderId");
        builder.HasIndex(r => r.SupplierId).HasDatabaseName("IX_PurchaseReturn_SupplierId");
        builder.HasIndex(r => r.Status).HasDatabaseName("IX_PurchaseReturn_Status");
        builder.HasIndex(r => r.WorkflowInstanceId).HasDatabaseName("IX_PurchaseReturn_WorkflowInstanceId");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Lines, line =>
        {
            line.ToTable("PurchaseReturnLine");
            line.WithOwner().HasForeignKey("PurchaseReturnId");
            line.HasKey(l => l.Id);
            line.Property(l => l.SourceGoodsReceiptLineId).IsRequired();
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.WarehouseId).IsRequired();
            line.Property(l => l.Quantity).HasColumnType("decimal(18,6)").IsRequired();
            line.Property(l => l.LotNumber).HasMaxLength(100);
            line.Property(l => l.BatchNumber).HasMaxLength(100);
            line.Property(l => l.Remark).HasMaxLength(1000);

            line.HasIndex(l => l.SourceGoodsReceiptLineId).HasDatabaseName("IX_PurchaseReturnLine_SourceGoodsReceiptLineId");
        });
        builder.Navigation(r => r.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
