using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using GoodsReceiptEntity = global::ERP.Modules.Purchase.Domain.GoodsReceipts.GoodsReceipt;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Configurations;

public sealed class GoodsReceiptConfiguration : IEntityTypeConfiguration<GoodsReceiptEntity>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptEntity> builder)
    {
        builder.ToTable("GoodsReceipt");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.CompanyId).IsRequired();
        builder.Property(r => r.Code).HasMaxLength(50).IsRequired();
        builder.Property(r => r.PurchaseOrderId).IsRequired();
        builder.Property(r => r.ReceiverId).IsRequired();
        builder.Property(r => r.ReceiverName).HasMaxLength(200).IsRequired();
        builder.Property(r => r.ReceiptDate).IsRequired();
        builder.Property(r => r.InspectionStatus).HasConversion<int>().IsRequired();
        builder.Property(r => r.Remark).HasMaxLength(1000);
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();
        builder.Property(r => r.WorkflowInstanceId);

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(r => new { r.CompanyId, r.Code }).IsUnique().HasDatabaseName("UX_GoodsReceipt_Company_Code");
        builder.HasIndex(r => r.TenantId).HasDatabaseName("IX_GoodsReceipt_TenantId");
        builder.HasIndex(r => r.PurchaseOrderId).HasDatabaseName("IX_GoodsReceipt_PurchaseOrderId");
        builder.HasIndex(r => r.Status).HasDatabaseName("IX_GoodsReceipt_Status");
        builder.HasIndex(r => r.WorkflowInstanceId).HasDatabaseName("IX_GoodsReceipt_WorkflowInstanceId");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Lines, line =>
        {
            line.ToTable("GoodsReceiptLine");
            line.WithOwner().HasForeignKey("GoodsReceiptId");
            line.HasKey(l => l.Id);
            line.Property(l => l.SourcePurchaseOrderLineId).IsRequired();
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.WarehouseId).IsRequired();
            line.Property(l => l.Quantity).HasColumnType("decimal(18,6)").IsRequired();
            line.Property(l => l.LotNumber).HasMaxLength(100);
            line.Property(l => l.BatchNumber).HasMaxLength(100);
            line.Property(l => l.Remark).HasMaxLength(1000);

            // Placeholder-only field (never forwarded to Inventory this pass) - stored as a simple
            // comma-joined string, mirroring InventoryReservation.SerialNumbers' own exact conversion
            // pattern (a separate, independent Purchase-side copy, not a shared type).
            line.Property(l => l.SerialNumbers)
                .HasConversion(
                    v => string.Join(',', v),
                    v => string.IsNullOrEmpty(v) ? new List<string>() : v.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(),
                    new ValueComparer<IReadOnlyCollection<string>>(
                        (a, b) => (a ?? new List<string>()).SequenceEqual(b ?? new List<string>()),
                        v => v.Aggregate(0, (hash, s) => HashCode.Combine(hash, s.GetHashCode())),
                        v => v.ToList()))
                .HasColumnName("SerialNumbers")
                .HasMaxLength(1000);

            line.HasIndex(l => l.SourcePurchaseOrderLineId).HasDatabaseName("IX_GoodsReceiptLine_SourcePurchaseOrderLineId");
        });
        builder.Navigation(r => r.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
