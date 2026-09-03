using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShipmentRequestEntity = global::ERP.Modules.Sales.Domain.ShipmentRequests.ShipmentRequest;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Configurations;

public sealed class ShipmentRequestConfiguration : IEntityTypeConfiguration<ShipmentRequestEntity>
{
    public void Configure(EntityTypeBuilder<ShipmentRequestEntity> builder)
    {
        builder.ToTable("ShipmentRequest");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.CompanyId).IsRequired();
        builder.Property(s => s.Code).HasMaxLength(50).IsRequired();
        builder.Property(s => s.SalesOrderId).IsRequired();
        builder.Property(s => s.WarehouseId).IsRequired();
        builder.Property(s => s.RequestedShipDate).IsRequired();
        builder.Property(s => s.Remark).HasMaxLength(1000);
        builder.Property(s => s.Status).HasConversion<int>().IsRequired();

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.CreatedBy).IsRequired();
        builder.Property(s => s.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(s => new { s.CompanyId, s.Code }).IsUnique().HasDatabaseName("UX_ShipmentRequest_Company_Code");
        builder.HasIndex(s => s.TenantId).HasDatabaseName("IX_ShipmentRequest_TenantId");
        builder.HasIndex(s => s.SalesOrderId).HasDatabaseName("IX_ShipmentRequest_SalesOrderId");
        builder.HasIndex(s => s.Status).HasDatabaseName("IX_ShipmentRequest_Status");

        builder.HasQueryFilter(s => s.DeletedAt == null);

        builder.OwnsMany(s => s.Lines, line =>
        {
            line.ToTable("ShipmentRequestLine");
            line.WithOwner().HasForeignKey("ShipmentRequestId");
            line.HasKey(l => l.Id);
            line.Property(l => l.SalesOrderLineId).IsRequired();
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.Quantity).HasColumnType("decimal(18,4)").IsRequired();
        });
        builder.Navigation(s => s.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
