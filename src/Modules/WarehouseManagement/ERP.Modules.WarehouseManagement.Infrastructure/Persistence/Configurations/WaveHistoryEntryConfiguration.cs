using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Configurations;

public sealed class WaveHistoryEntryConfiguration : IEntityTypeConfiguration<WaveHistoryEntry>
{
    public void Configure(EntityTypeBuilder<WaveHistoryEntry> builder)
    {
        builder.ToTable("WaveHistoryEntry");
        builder.HasKey(h => h.Id);

        builder.Property(h => h.WaveId).IsRequired();
        builder.Property(h => h.EventType).HasMaxLength(50).IsRequired();
        builder.Property(h => h.Detail).HasMaxLength(1000).IsRequired();
        builder.Property(h => h.OccurredAt).IsRequired();
        builder.Property(h => h.ActorId);

        builder.HasIndex(h => h.WaveId).HasDatabaseName("IX_WaveHistoryEntry_WaveId");
    }
}
