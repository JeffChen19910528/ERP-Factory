using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using InvoiceRequestEntity = global::ERP.Modules.Sales.Domain.InvoiceRequests.InvoiceRequest;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Configurations;

public sealed class InvoiceRequestConfiguration : IEntityTypeConfiguration<InvoiceRequestEntity>
{
    public void Configure(EntityTypeBuilder<InvoiceRequestEntity> builder)
    {
        builder.ToTable("InvoiceRequest");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.CompanyId).IsRequired();
        builder.Property(r => r.Code).HasMaxLength(50).IsRequired();
        builder.Property(r => r.SalesOrderId).IsRequired();
        builder.Property(r => r.ShipmentId).IsRequired();
        builder.Property(r => r.CustomerId).IsRequired();
        builder.Property(r => r.CurrencyId).IsRequired();
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();
        builder.Property(r => r.WorkflowInstanceId);

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(r => new { r.CompanyId, r.Code }).IsUnique().HasDatabaseName("UX_InvoiceRequest_Company_Code");
        builder.HasIndex(r => r.TenantId).HasDatabaseName("IX_InvoiceRequest_TenantId");
        builder.HasIndex(r => r.SalesOrderId).HasDatabaseName("IX_InvoiceRequest_SalesOrderId");
        builder.HasIndex(r => r.ShipmentId).HasDatabaseName("IX_InvoiceRequest_ShipmentId");
        builder.HasIndex(r => r.CustomerId).HasDatabaseName("IX_InvoiceRequest_CustomerId");
        builder.HasIndex(r => r.Status).HasDatabaseName("IX_InvoiceRequest_Status");
        builder.HasIndex(r => r.WorkflowInstanceId).HasDatabaseName("IX_InvoiceRequest_WorkflowInstanceId");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Lines, line =>
        {
            line.ToTable("InvoiceRequestLine");
            line.WithOwner().HasForeignKey("InvoiceRequestId");
            line.HasKey(l => l.Id);
            line.Property(l => l.SalesOrderLineId).IsRequired();
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.Quantity).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.UnitPrice).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.LineAmount).HasColumnType("decimal(18,4)").IsRequired();
        });
        builder.Navigation(r => r.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
