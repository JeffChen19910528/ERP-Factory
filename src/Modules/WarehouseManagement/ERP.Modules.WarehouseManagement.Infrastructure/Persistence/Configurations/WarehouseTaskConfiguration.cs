using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WarehouseTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTask;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Configurations;

public sealed class WarehouseTaskConfiguration : IEntityTypeConfiguration<WarehouseTaskAggregate>
{
    public void Configure(EntityTypeBuilder<WarehouseTaskAggregate> builder)
    {
        builder.ToTable("WarehouseTask");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TenantId).IsRequired();
        builder.Property(t => t.CompanyId).IsRequired();
        builder.Property(t => t.TaskType).HasConversion<int>().IsRequired();
        builder.Property(t => t.WarehouseId).IsRequired();
        builder.Property(t => t.ProductId).IsRequired();
        builder.Property(t => t.Quantity).HasColumnType("decimal(18,6)").IsRequired();
        builder.Property(t => t.LotNumber).HasMaxLength(100);
        builder.Property(t => t.BatchNumber).HasMaxLength(100);
        builder.Property(t => t.SerialNumbers).HasMaxLength(2000);
        builder.Property(t => t.SourceBinId);
        builder.Property(t => t.DestinationBinId);
        builder.Property(t => t.Priority).HasConversion<int>().IsRequired();
        builder.Property(t => t.Status).HasConversion<int>().IsRequired();
        builder.Property(t => t.AssignedToUserId);
        builder.Property(t => t.AssignedToUserName).HasMaxLength(200);
        builder.Property(t => t.SourceReferenceType).HasMaxLength(100);
        builder.Property(t => t.SourceReferenceId);
        builder.Property(t => t.Remark).HasMaxLength(1000);

        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.CreatedBy).IsRequired();
        builder.Property(t => t.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(t => t.TenantId).HasDatabaseName("IX_WarehouseTask_TenantId");
        builder.HasIndex(t => t.CompanyId).HasDatabaseName("IX_WarehouseTask_CompanyId");
        builder.HasIndex(t => t.WarehouseId).HasDatabaseName("IX_WarehouseTask_WarehouseId");
        builder.HasIndex(t => t.ProductId).HasDatabaseName("IX_WarehouseTask_ProductId");
        builder.HasIndex(t => t.TaskType).HasDatabaseName("IX_WarehouseTask_TaskType");
        builder.HasIndex(t => t.Status).HasDatabaseName("IX_WarehouseTask_Status");
        builder.HasIndex(t => t.Priority).HasDatabaseName("IX_WarehouseTask_Priority");
        builder.HasIndex(t => t.AssignedToUserId).HasDatabaseName("IX_WarehouseTask_AssignedToUserId");
        builder.HasIndex(t => t.SourceBinId).HasDatabaseName("IX_WarehouseTask_SourceBinId");
        builder.HasIndex(t => t.DestinationBinId).HasDatabaseName("IX_WarehouseTask_DestinationBinId");

        // No IsDeleted query filter - WarehouseTask is never soft- or hard-deleted (Business Rule 9,
        // docs/specifications/usecases/warehouse/WarehouseTask.md); its terminal Completed/Cancelled Status
        // values are retained as history instead.

        // SourceBinId/DestinationBinId are plain scalar Guid? references to Bin, not an EF navigation
        // relationship - DDD convention for referencing another aggregate root by Id only, even within the
        // same module/database (mirrors how ProductId/WarehouseId are treated everywhere else).
    }
}
