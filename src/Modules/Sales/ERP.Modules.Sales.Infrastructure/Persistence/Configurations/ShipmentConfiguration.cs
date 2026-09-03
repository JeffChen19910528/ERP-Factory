using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentEntity = global::ERP.Modules.Sales.Domain.Shipments.Shipment;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Configurations;

public sealed class ShipmentConfiguration : IEntityTypeConfiguration<ShipmentEntity>
{
    public void Configure(EntityTypeBuilder<ShipmentEntity> builder)
    {
        builder.ToTable("Shipment");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.CompanyId).IsRequired();
        builder.Property(s => s.Code).HasMaxLength(50).IsRequired();
        builder.Property(s => s.SalesOrderId).IsRequired();
        builder.Property(s => s.WarehouseId).IsRequired();
        builder.Property(s => s.Status).HasConversion<int>().IsRequired();
        builder.Property(s => s.CarrierName).HasMaxLength(200);
        builder.Property(s => s.CarrierService).HasMaxLength(200);
        builder.Property(s => s.TrackingNumber).HasMaxLength(100);
        builder.Property(s => s.ShippingCost).HasColumnType("decimal(18,4)");
        builder.Property(s => s.ShipDate);
        builder.Property(s => s.EstimatedDeliveryDate);
        builder.Property(s => s.ActualDeliveryDate);
        builder.Property(s => s.DeliveryNote).HasMaxLength(1000);
        builder.Property(s => s.Remark).HasMaxLength(1000);

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.CreatedBy).IsRequired();
        builder.Property(s => s.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(s => new { s.CompanyId, s.Code }).IsUnique().HasDatabaseName("UX_Shipment_Company_Code");
        builder.HasIndex(s => s.TenantId).HasDatabaseName("IX_Shipment_TenantId");
        builder.HasIndex(s => s.SalesOrderId).HasDatabaseName("IX_Shipment_SalesOrderId");
        builder.HasIndex(s => s.Status).HasDatabaseName("IX_Shipment_Status");
        builder.HasIndex(s => s.TrackingNumber).HasDatabaseName("IX_Shipment_TrackingNumber");

        builder.HasQueryFilter(s => s.DeletedAt == null);

        builder.OwnsMany(s => s.Lines, line =>
        {
            line.ToTable("ShipmentLine");
            line.WithOwner().HasForeignKey("ShipmentId");
            line.HasKey(l => l.Id);
            line.Property(l => l.SalesOrderLineId).IsRequired();
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.Quantity).HasColumnType("decimal(18,4)").IsRequired();
        });
        builder.Navigation(s => s.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(s => s.History, history =>
        {
            history.ToTable("ShipmentHistoryEntry");
            history.WithOwner().HasForeignKey("ShipmentId");
            history.HasKey(h => h.Id);
            history.Property(h => h.Action).HasConversion<int>().IsRequired();
            history.Property(h => h.OperatorId).IsRequired();
            history.Property(h => h.WarehouseId).IsRequired();
            history.Property(h => h.CarrierName).HasMaxLength(200);
            history.Property(h => h.TrackingNumber).HasMaxLength(100);
            history.Property(h => h.Status).HasConversion<int>().IsRequired();
            history.Property(h => h.Reason).HasMaxLength(500);
            history.Property(h => h.OccurredAt).IsRequired();
        });
        builder.Navigation(s => s.History).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
