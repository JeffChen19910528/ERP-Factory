using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CrossDockTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.CrossDockTask;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Configurations;

public sealed class CrossDockTaskConfiguration : IEntityTypeConfiguration<CrossDockTaskAggregate>
{
    public void Configure(EntityTypeBuilder<CrossDockTaskAggregate> builder)
    {
        builder.ToTable("CrossDockTask");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TenantId).IsRequired();
        builder.Property(t => t.CompanyId).IsRequired();
        builder.Property(t => t.WarehouseTaskId).IsRequired();
        builder.Property(t => t.SourceBinId).IsRequired();
        builder.Property(t => t.DestinationBinId).IsRequired();
        builder.Property(t => t.Status).HasConversion<int>().IsRequired();
        builder.Property(t => t.IsSourceBinConfirmed).IsRequired();
        builder.Property(t => t.IsItemConfirmed).IsRequired();
        builder.Property(t => t.IsDestinationBinConfirmed).IsRequired();
        builder.Property(t => t.ConfirmedLotNumber).HasMaxLength(100);
        builder.Property(t => t.ConfirmedBatchNumber).HasMaxLength(100);
        builder.Property(t => t.ConfirmedSerialNumbers).HasMaxLength(2000);
        builder.Property(t => t.ExceptionReason).HasMaxLength(500);
        builder.Property(t => t.SourceReferenceType).HasMaxLength(200);
        builder.Property(t => t.SourceReferenceId);
        builder.Property(t => t.DemandReferenceType).HasMaxLength(200);
        builder.Property(t => t.DemandReferenceId);
        builder.Property(t => t.Remark).HasMaxLength(1000);

        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.CreatedBy).IsRequired();
        builder.Property(t => t.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(t => t.TenantId).HasDatabaseName("IX_CrossDockTask_TenantId");
        builder.HasIndex(t => t.WarehouseTaskId).IsUnique().HasDatabaseName("UX_CrossDockTask_WarehouseTaskId");
        builder.HasIndex(t => t.Status).HasDatabaseName("IX_CrossDockTask_Status");

        // No IsDeleted query filter - CrossDockTask, like PutAwayTask/Wave/WarehouseTask, is never soft- or
        // hard-deleted; its terminal Completed/Cancelled status is retained as history.
    }
}
