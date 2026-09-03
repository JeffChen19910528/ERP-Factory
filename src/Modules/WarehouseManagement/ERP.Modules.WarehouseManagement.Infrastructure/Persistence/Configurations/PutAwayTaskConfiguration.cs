using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PutAwayTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.PutAway.PutAwayTask;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Configurations;

public sealed class PutAwayTaskConfiguration : IEntityTypeConfiguration<PutAwayTaskAggregate>
{
    public void Configure(EntityTypeBuilder<PutAwayTaskAggregate> builder)
    {
        builder.ToTable("PutAwayTask");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TenantId).IsRequired();
        builder.Property(t => t.CompanyId).IsRequired();
        builder.Property(t => t.WarehouseTaskId).IsRequired();
        builder.Property(t => t.Strategy).HasConversion<int>().IsRequired();
        builder.Property(t => t.SuggestedBinId).IsRequired();
        builder.Property(t => t.IsDirected).IsRequired();
        builder.Property(t => t.Status).HasConversion<int>().IsRequired();
        builder.Property(t => t.ConfirmedBinId);
        builder.Property(t => t.IsItemConfirmed).IsRequired();
        builder.Property(t => t.ConfirmedLotNumber).HasMaxLength(100);
        builder.Property(t => t.ConfirmedBatchNumber).HasMaxLength(100);
        builder.Property(t => t.ConfirmedSerialNumbers).HasMaxLength(2000);
        builder.Property(t => t.ExceptionReason).HasMaxLength(500);

        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.CreatedBy).IsRequired();
        builder.Property(t => t.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(t => t.TenantId).HasDatabaseName("IX_PutAwayTask_TenantId");
        builder.HasIndex(t => t.WarehouseTaskId).IsUnique().HasDatabaseName("UX_PutAwayTask_WarehouseTaskId");
        builder.HasIndex(t => t.Status).HasDatabaseName("IX_PutAwayTask_Status");

        // No IsDeleted query filter - PutAwayTask, like WarehouseTask, is never soft- or hard-deleted; its
        // terminal Completed status is retained as history.
    }
}
