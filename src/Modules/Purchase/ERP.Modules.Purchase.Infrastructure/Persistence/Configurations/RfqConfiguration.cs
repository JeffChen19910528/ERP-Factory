using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RfqEntity = global::ERP.Modules.Purchase.Domain.Rfqs.Rfq;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Configurations;

public sealed class RfqConfiguration : IEntityTypeConfiguration<RfqEntity>
{
    public void Configure(EntityTypeBuilder<RfqEntity> builder)
    {
        builder.ToTable("Rfq");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.CompanyId).IsRequired();
        builder.Property(r => r.Code).HasMaxLength(50).IsRequired();
        builder.Property(r => r.PreviousRfqId);
        builder.Property(r => r.ExpirationDate).IsRequired();
        builder.Property(r => r.Remark).HasMaxLength(1000);
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(r => new { r.CompanyId, r.Code }).IsUnique().HasDatabaseName("UX_Rfq_Company_Code");
        builder.HasIndex(r => r.TenantId).HasDatabaseName("IX_Rfq_TenantId");
        builder.HasIndex(r => r.Status).HasDatabaseName("IX_Rfq_Status");
        builder.HasIndex(r => r.ExpirationDate).HasDatabaseName("IX_Rfq_ExpirationDate");
        builder.HasIndex(r => r.PreviousRfqId).HasDatabaseName("IX_Rfq_PreviousRfqId");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Lines, line =>
        {
            line.ToTable("RfqLine");
            line.WithOwner().HasForeignKey("RfqId");
            line.HasKey(l => l.Id);
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.Description).HasMaxLength(500);
            line.Property(l => l.Quantity).HasColumnType("decimal(18,6)").IsRequired();
            line.Property(l => l.WarehouseId).IsRequired();
        });
        builder.Navigation(r => r.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(r => r.SourceRequests, sourceRequest =>
        {
            sourceRequest.ToTable("RfqSourceRequest");
            sourceRequest.WithOwner().HasForeignKey("RfqId");
            sourceRequest.HasKey(s => s.Id);
            sourceRequest.Property(s => s.PurchaseRequestId).IsRequired();
            sourceRequest.HasIndex(s => s.PurchaseRequestId).HasDatabaseName("IX_RfqSourceRequest_PurchaseRequestId");
        });
        builder.Navigation(r => r.SourceRequests).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(r => r.Suppliers, supplier =>
        {
            supplier.ToTable("RfqSupplierInvitation");
            supplier.WithOwner().HasForeignKey("RfqId");
            supplier.HasKey(s => s.Id);
            supplier.Property(s => s.SupplierId).IsRequired();
            supplier.Property(s => s.InvitedAt).IsRequired();
            supplier.HasIndex(s => s.SupplierId).HasDatabaseName("IX_RfqSupplierInvitation_SupplierId");
        });
        builder.Navigation(r => r.Suppliers).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
