using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using InventoryReservationEntity = global::ERP.Modules.Inventory.Domain.Reservations.InventoryReservation;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class InventoryReservationConfiguration : IEntityTypeConfiguration<InventoryReservationEntity>
{
    public void Configure(EntityTypeBuilder<InventoryReservationEntity> builder)
    {
        builder.ToTable("InventoryReservation");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.CompanyId).IsRequired();
        builder.Property(r => r.SourceModule).HasMaxLength(100).IsRequired();
        builder.Property(r => r.SourceEntityId).HasMaxLength(100).IsRequired();
        builder.Property(r => r.WarehouseId).IsRequired();
        builder.Property(r => r.Priority).IsRequired();
        builder.Property(r => r.ExpiresAt);
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(r => new { r.SourceModule, r.SourceEntityId }).IsUnique().HasDatabaseName("UX_InventoryReservation_Source");
        builder.HasIndex(r => r.CompanyId).HasDatabaseName("IX_InventoryReservation_CompanyId");
        builder.HasIndex(r => r.Status).HasDatabaseName("IX_InventoryReservation_Status");
        builder.HasIndex(r => r.ExpiresAt).HasDatabaseName("IX_InventoryReservation_ExpiresAt");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.RequestLines, line =>
        {
            line.ToTable("ReservationRequestLine");
            line.WithOwner().HasForeignKey("InventoryReservationId");
            line.HasKey(l => l.Id);
            line.Property(l => l.LineNumber).IsRequired();
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.RequestedQuantity).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.RequestedWarehouseId);
            line.Property(l => l.AllocatedQuantity).HasColumnType("decimal(18,4)").IsRequired();
            line.Ignore(l => l.RemainingQuantity);
            line.HasIndex("InventoryReservationId", "LineNumber").IsUnique().HasDatabaseName("UX_ReservationRequestLine_Reservation_LineNumber");
        });
        builder.Navigation(r => r.RequestLines).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(r => r.Allocations, allocation =>
        {
            allocation.ToTable("ReservationAllocation");
            allocation.WithOwner().HasForeignKey("InventoryReservationId");
            allocation.HasKey(a => a.Id);
            allocation.Property(a => a.LineNumber).IsRequired();
            allocation.Property(a => a.ProductId).IsRequired();
            allocation.Property(a => a.WarehouseId).IsRequired();
            allocation.Property(a => a.StockItemId).IsRequired();
            allocation.Property(a => a.LotNumber).HasMaxLength(100);
            allocation.Property(a => a.BatchNumber).HasMaxLength(100);
            allocation.Property(a => a.Quantity).HasColumnType("decimal(18,4)").IsRequired();
            allocation.Property(a => a.IsReleased).IsRequired();
            allocation.Property(a => a.FulfilledQuantity).HasColumnType("decimal(18,4)").IsRequired();
            allocation.Ignore(a => a.RemainingToFulfill);
            allocation.Ignore(a => a.IsFulfilled);

            allocation.Property(a => a.SerialNumbers)
                .HasConversion(
                    v => string.Join(',', v),
                    v => string.IsNullOrEmpty(v) ? new List<string>() : v.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList(),
                    new ValueComparer<IReadOnlyCollection<string>>(
                        (a, b) => (a ?? new List<string>()).SequenceEqual(b ?? new List<string>()),
                        v => v.Aggregate(0, (hash, s) => HashCode.Combine(hash, s.GetHashCode())),
                        v => v.ToList()))
                .HasColumnName("SerialNumbers")
                .HasMaxLength(1000);

            allocation.HasIndex("InventoryReservationId", "StockItemId").HasDatabaseName("IX_ReservationAllocation_Reservation_StockItem");
        });
        builder.Navigation(r => r.Allocations).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(r => r.History, history =>
        {
            history.ToTable("ReservationHistoryEntry");
            history.WithOwner().HasForeignKey("InventoryReservationId");
            history.HasKey(h => h.Id);
            history.Property(h => h.Action).HasConversion<int>().IsRequired();
            history.Property(h => h.OperatorId).IsRequired();
            history.Property(h => h.WarehouseId);
            history.Property(h => h.LotNumber).HasMaxLength(100);
            history.Property(h => h.SerialNumber).HasMaxLength(100);
            history.Property(h => h.Quantity).HasColumnType("decimal(18,4)");
            history.Property(h => h.Reason).HasMaxLength(500);
            history.Property(h => h.OccurredAt).IsRequired();
        });
        builder.Navigation(r => r.History).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
