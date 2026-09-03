using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockAdjustmentAggregate = global::ERP.Modules.Inventory.Domain.StockAdjustments.StockAdjustment;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class StockAdjustmentConfiguration : IEntityTypeConfiguration<StockAdjustmentAggregate>
{
    public void Configure(EntityTypeBuilder<StockAdjustmentAggregate> builder)
    {
        builder.ToTable("StockAdjustment");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.TenantId).IsRequired();
        builder.Property(a => a.CompanyId).IsRequired();
        builder.Property(a => a.Code).HasMaxLength(50).IsRequired();
        builder.Property(a => a.Reason).HasMaxLength(500).IsRequired();
        builder.Property(a => a.ReferenceDocumentType).HasMaxLength(200);
        builder.Property(a => a.ReferenceDocumentId);
        builder.Property(a => a.RequestedBy).IsRequired();
        builder.Property(a => a.RequestedByName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Remark).HasMaxLength(1000);
        builder.Property(a => a.Status).HasConversion<int>().IsRequired();
        builder.Property(a => a.WorkflowInstanceId);

        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.CreatedBy).IsRequired();
        builder.Property(a => a.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(a => new { a.CompanyId, a.Code }).IsUnique().HasDatabaseName("UX_StockAdjustment_Company_Code");
        builder.HasIndex(a => a.TenantId).HasDatabaseName("IX_StockAdjustment_TenantId");
        builder.HasIndex(a => a.Status).HasDatabaseName("IX_StockAdjustment_Status");
        builder.HasIndex(a => a.WorkflowInstanceId).HasDatabaseName("IX_StockAdjustment_WorkflowInstanceId");

        builder.HasQueryFilter(a => a.DeletedAt == null);

        builder.OwnsMany(a => a.Lines, line =>
        {
            line.ToTable("StockAdjustmentLine");
            line.WithOwner().HasForeignKey("StockAdjustmentId");
            line.HasKey(l => l.Id);
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.WarehouseId).IsRequired();
            line.Property(l => l.LotNumber).HasMaxLength(100);
            line.Property(l => l.BatchNumber).HasMaxLength(100);
            line.Property(l => l.Direction).HasConversion<int>().IsRequired();
            line.Property(l => l.Quantity).HasColumnType("decimal(18,6)").IsRequired();
            line.Property(l => l.Remark).HasMaxLength(1000);

            line.HasIndex(l => l.ProductId).HasDatabaseName("IX_StockAdjustmentLine_ProductId");
        });
        builder.Navigation(a => a.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
