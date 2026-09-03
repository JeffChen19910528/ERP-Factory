using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockTransferAggregate = global::ERP.Modules.Inventory.Domain.StockTransfers.StockTransfer;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class StockTransferConfiguration : IEntityTypeConfiguration<StockTransferAggregate>
{
    public void Configure(EntityTypeBuilder<StockTransferAggregate> builder)
    {
        builder.ToTable("StockTransfer");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TenantId).IsRequired();
        builder.Property(t => t.CompanyId).IsRequired();
        builder.Property(t => t.Code).HasMaxLength(50).IsRequired();
        builder.Property(t => t.SourceWarehouseId).IsRequired();
        builder.Property(t => t.DestinationWarehouseId).IsRequired();
        builder.Property(t => t.TransferReason).HasMaxLength(500).IsRequired();
        builder.Property(t => t.TransferDate).IsRequired();
        builder.Property(t => t.RequestedBy).IsRequired();
        builder.Property(t => t.RequestedByName).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Remark).HasMaxLength(1000);
        builder.Property(t => t.Status).HasConversion<int>().IsRequired();
        builder.Property(t => t.WorkflowInstanceId);

        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.CreatedBy).IsRequired();
        builder.Property(t => t.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(t => new { t.CompanyId, t.Code }).IsUnique().HasDatabaseName("UX_StockTransfer_Company_Code");
        builder.HasIndex(t => t.TenantId).HasDatabaseName("IX_StockTransfer_TenantId");
        builder.HasIndex(t => t.SourceWarehouseId).HasDatabaseName("IX_StockTransfer_SourceWarehouseId");
        builder.HasIndex(t => t.DestinationWarehouseId).HasDatabaseName("IX_StockTransfer_DestinationWarehouseId");
        builder.HasIndex(t => t.Status).HasDatabaseName("IX_StockTransfer_Status");
        builder.HasIndex(t => t.WorkflowInstanceId).HasDatabaseName("IX_StockTransfer_WorkflowInstanceId");

        builder.HasQueryFilter(t => t.DeletedAt == null);

        builder.OwnsMany(t => t.Lines, line =>
        {
            line.ToTable("StockTransferLine");
            line.WithOwner().HasForeignKey("StockTransferId");
            line.HasKey(l => l.Id);
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.LotNumber).HasMaxLength(100);
            line.Property(l => l.BatchNumber).HasMaxLength(100);
            line.Property(l => l.SourceZoneCode).HasMaxLength(100);
            line.Property(l => l.DestinationZoneCode).HasMaxLength(100);
            line.Property(l => l.Quantity).HasColumnType("decimal(18,6)").IsRequired();
            line.Property(l => l.Remark).HasMaxLength(1000);

            line.HasIndex(l => l.ProductId).HasDatabaseName("IX_StockTransferLine_ProductId");
        });
        builder.Navigation(t => t.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
