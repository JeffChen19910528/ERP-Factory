using ERP.SharedKernel.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalesOrderEntity = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrder;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Configurations;

public sealed class SalesOrderConfiguration : IEntityTypeConfiguration<SalesOrderEntity>
{
    public void Configure(EntityTypeBuilder<SalesOrderEntity> builder)
    {
        builder.ToTable("SalesOrder");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.TenantId).IsRequired();
        builder.Property(o => o.CompanyId).IsRequired();
        builder.Property(o => o.Code).HasMaxLength(50).IsRequired();
        builder.Property(o => o.CustomerId).IsRequired();
        builder.Property(o => o.WarehouseId).IsRequired();
        builder.Property(o => o.CurrencyId).IsRequired();
        builder.Property(o => o.PriceListId);
        builder.Property(o => o.ExchangeRate).HasColumnType("decimal(18,6)").IsRequired();
        builder.Property(o => o.OrderDate).IsRequired();
        builder.Property(o => o.DeliveryDate).IsRequired();
        builder.Property(o => o.Remark).HasMaxLength(1000);
        builder.Property(o => o.Status).HasConversion<int>().IsRequired();

        builder.Property(o => o.DocumentDiscountPercentage)
            .HasConversion(p => p.Value, v => Percentage.Create(v))
            .HasColumnType("decimal(5,2)")
            .IsRequired();

        builder.Property(o => o.CreatedAt).IsRequired();
        builder.Property(o => o.CreatedBy).IsRequired();
        builder.Property(o => o.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(o => new { o.CompanyId, o.Code }).IsUnique().HasDatabaseName("UX_SalesOrder_Company_Code");
        builder.HasIndex(o => o.TenantId).HasDatabaseName("IX_SalesOrder_TenantId");
        builder.HasIndex(o => o.CustomerId).HasDatabaseName("IX_SalesOrder_CustomerId");
        builder.HasIndex(o => o.Status).HasDatabaseName("IX_SalesOrder_Status");

        builder.HasQueryFilter(o => o.DeletedAt == null);

        builder.OwnsMany(o => o.Lines, line =>
        {
            line.ToTable("SalesOrderLine");
            line.WithOwner().HasForeignKey("SalesOrderId");
            line.HasKey(l => l.Id);
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.Quantity).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.DiscountPercentage)
                .HasConversion(p => p.Value, v => Percentage.Create(v))
                .HasColumnType("decimal(5,2)")
                .IsRequired();
            line.Property(l => l.TaxAmount).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.LineTotal).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.Remark).HasMaxLength(500);
        });
        builder.Navigation(o => o.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
