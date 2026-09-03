using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PickListAggregate = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickList;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Configurations;

public sealed class PickListConfiguration : IEntityTypeConfiguration<PickListAggregate>
{
    public void Configure(EntityTypeBuilder<PickListAggregate> builder)
    {
        builder.ToTable("PickList");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.CompanyId).IsRequired();
        builder.Property(p => p.ShipmentId).IsRequired();
        builder.Property(p => p.WarehouseId).IsRequired();
        builder.Property(p => p.PickingStrategy).HasConversion<int>().IsRequired();
        builder.Property(p => p.Status).HasConversion<int>().IsRequired();
        builder.Property(p => p.Remark).HasMaxLength(1000);

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.CreatedBy).IsRequired();
        builder.Property(p => p.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(p => p.TenantId).HasDatabaseName("IX_PickList_TenantId");
        builder.HasIndex(p => p.ShipmentId).IsUnique().HasDatabaseName("UX_PickList_ShipmentId");
        builder.HasIndex(p => p.Status).HasDatabaseName("IX_PickList_Status");

        // No IsDeleted query filter - PickList, like WarehouseTask/PutAwayTask, is never soft- or
        // hard-deleted; its terminal Completed/Cancelled status is retained as history.

        builder.OwnsMany(p => p.Lines, line =>
        {
            line.ToTable("PickListLine");
            line.WithOwner().HasForeignKey("PickListId");
            line.HasKey(l => l.Id);

            line.Property(l => l.ShipmentLineId).IsRequired();
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.RequestedQuantity).HasColumnType("decimal(18,6)").IsRequired();
            line.Property(l => l.PickedQuantity).HasColumnType("decimal(18,6)").IsRequired();
            line.Property(l => l.SuggestedBinId);
            line.Property(l => l.IsDirected).IsRequired();
            line.Property(l => l.WarehouseTaskId).IsRequired();
            line.Property(l => l.LineStatus).HasConversion<int>().IsRequired();
            line.Property(l => l.ConfirmedBinId);
            line.Property(l => l.ConfirmedLotNumber).HasMaxLength(100);
            line.Property(l => l.ConfirmedBatchNumber).HasMaxLength(100);
            line.Property(l => l.ConfirmedSerialNumbers).HasMaxLength(2000);
            line.Property(l => l.ShortPickReason).HasMaxLength(500);
            line.Property(l => l.ExceptionReason).HasMaxLength(500);

            line.HasIndex(l => l.ShipmentLineId).HasDatabaseName("IX_PickListLine_ShipmentLineId");
            line.HasIndex(l => l.WarehouseTaskId).IsUnique().HasDatabaseName("UX_PickListLine_WarehouseTaskId");
            line.HasIndex(l => l.LineStatus).HasDatabaseName("IX_PickListLine_LineStatus");
        });
        builder.Navigation(p => p.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
