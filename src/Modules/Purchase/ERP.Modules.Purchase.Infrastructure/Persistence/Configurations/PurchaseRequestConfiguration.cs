using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PurchaseRequestEntity = global::ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Configurations;

public sealed class PurchaseRequestConfiguration : IEntityTypeConfiguration<PurchaseRequestEntity>
{
    public void Configure(EntityTypeBuilder<PurchaseRequestEntity> builder)
    {
        builder.ToTable("PurchaseRequest");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.CompanyId).IsRequired();
        builder.Property(r => r.Code).HasMaxLength(50).IsRequired();
        builder.Property(r => r.DepartmentId).IsRequired();
        builder.Property(r => r.RequestedBy).IsRequired();
        builder.Property(r => r.RequestedByName).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Priority).HasConversion<int>().IsRequired();
        builder.Property(r => r.RequiredDate).IsRequired();
        builder.Property(r => r.CostCenter).HasMaxLength(100);
        builder.Property(r => r.BudgetReference).HasMaxLength(100);
        builder.Property(r => r.Remark).HasMaxLength(1000);
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();
        builder.Property(r => r.WorkflowInstanceId);

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(r => new { r.CompanyId, r.Code }).IsUnique().HasDatabaseName("UX_PurchaseRequest_Company_Code");
        builder.HasIndex(r => r.TenantId).HasDatabaseName("IX_PurchaseRequest_TenantId");
        builder.HasIndex(r => r.DepartmentId).HasDatabaseName("IX_PurchaseRequest_DepartmentId");
        builder.HasIndex(r => r.Status).HasDatabaseName("IX_PurchaseRequest_Status");
        builder.HasIndex(r => r.WorkflowInstanceId).HasDatabaseName("IX_PurchaseRequest_WorkflowInstanceId");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Lines, line =>
        {
            line.ToTable("PurchaseRequestLine");
            line.WithOwner().HasForeignKey("PurchaseRequestId");
            line.HasKey(l => l.Id);
            line.Property(l => l.ProductId).IsRequired();
            line.Property(l => l.Description).HasMaxLength(500);
            line.Property(l => l.Quantity).HasColumnType("decimal(18,4)").IsRequired();
            line.Property(l => l.WarehouseId).IsRequired();
            line.Property(l => l.Remark).HasMaxLength(500);
        });
        builder.Navigation(r => r.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
