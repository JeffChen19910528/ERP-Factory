using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SalesReturnEntity = global::ERP.Modules.Sales.Domain.SalesReturns.SalesReturn;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Configurations;

public sealed class SalesReturnConfiguration : IEntityTypeConfiguration<SalesReturnEntity>
{
    public void Configure(EntityTypeBuilder<SalesReturnEntity> builder)
    {
        builder.ToTable("SalesReturn");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.CompanyId).IsRequired();
        builder.Property(r => r.Code).HasMaxLength(50).IsRequired();
        builder.Property(r => r.SalesOrderId).IsRequired();
        builder.Property(r => r.CustomerId).IsRequired();
        builder.Property(r => r.WarehouseId).IsRequired();
        builder.Property(r => r.ReturnDate).IsRequired();
        builder.Property(r => r.Reason).HasMaxLength(1000);
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();
        builder.Property(r => r.WorkflowInstanceId);

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(r => new { r.CompanyId, r.Code }).IsUnique().HasDatabaseName("UX_SalesReturn_Company_Code");
        builder.HasIndex(r => r.TenantId).HasDatabaseName("IX_SalesReturn_TenantId");
        builder.HasIndex(r => r.SalesOrderId).HasDatabaseName("IX_SalesReturn_SalesOrderId");
        builder.HasIndex(r => r.Status).HasDatabaseName("IX_SalesReturn_Status");
        builder.HasIndex(r => r.WorkflowInstanceId).HasDatabaseName("IX_SalesReturn_WorkflowInstanceId");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Lines, line =>
        {
            line.ToTable("SalesReturnLine");
            line.WithOwner().HasForeignKey("SalesReturnId");
            line.HasKey(l => l.Id);
            line.Property(l => l.SalesOrderLineId).IsRequired();
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.Quantity).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.LineTotal).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.Reason).HasMaxLength(500);
        });
        builder.Navigation(r => r.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
