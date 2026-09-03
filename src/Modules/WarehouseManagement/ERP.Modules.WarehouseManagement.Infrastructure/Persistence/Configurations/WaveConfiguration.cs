using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using WaveAggregate = global::ERP.Modules.WarehouseManagement.Domain.Waves.Wave;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Configurations;

public sealed class WaveConfiguration : IEntityTypeConfiguration<WaveAggregate>
{
    public void Configure(EntityTypeBuilder<WaveAggregate> builder)
    {
        builder.ToTable("Wave");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.TenantId).IsRequired();
        builder.Property(w => w.CompanyId).IsRequired();
        builder.Property(w => w.WarehouseId).IsRequired();
        builder.Property(w => w.Priority).HasConversion<int>().IsRequired();
        builder.Property(w => w.Status).HasConversion<int>().IsRequired();
        builder.Property(w => w.Remark).HasMaxLength(1000);

        builder.Property(w => w.CreatedAt).IsRequired();
        builder.Property(w => w.CreatedBy).IsRequired();
        builder.Property(w => w.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(w => w.TenantId).HasDatabaseName("IX_Wave_TenantId");
        builder.HasIndex(w => w.WarehouseId).HasDatabaseName("IX_Wave_WarehouseId");
        builder.HasIndex(w => w.Status).HasDatabaseName("IX_Wave_Status");

        // No IsDeleted query filter - Wave, like PickList/WarehouseTask/PutAwayTask, is never soft- or
        // hard-deleted; its terminal Completed/Cancelled status is retained as history.

        builder.OwnsMany(w => w.Lines, line =>
        {
            line.ToTable("WaveLine");
            line.WithOwner().HasForeignKey("WaveId");
            line.HasKey(l => l.Id);

            line.Property(l => l.PickListId).IsRequired();
            line.Property(l => l.ShipmentId).IsRequired();

            line.HasIndex(l => l.PickListId).HasDatabaseName("IX_WaveLine_PickListId");
        });
        builder.Navigation(w => w.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
