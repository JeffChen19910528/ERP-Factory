using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Configurations;

public sealed class WarehouseTaskHistoryEntryConfiguration : IEntityTypeConfiguration<WarehouseTaskHistoryEntry>
{
    public void Configure(EntityTypeBuilder<WarehouseTaskHistoryEntry> builder)
    {
        builder.ToTable("WarehouseTaskHistoryEntry");
        builder.HasKey(h => h.Id);

        builder.Property(h => h.WarehouseTaskId).IsRequired();
        builder.Property(h => h.EventType).HasMaxLength(50).IsRequired();
        builder.Property(h => h.Description).HasMaxLength(1000).IsRequired();
        builder.Property(h => h.OccurredAt).IsRequired();

        builder.HasIndex(h => h.WarehouseTaskId).HasDatabaseName("IX_WarehouseTaskHistoryEntry_WarehouseTaskId");
    }
}
