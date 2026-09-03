using ERP.Modules.WarehouseManagement.Infrastructure.Persistence.History;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.WarehouseManagement.Infrastructure.Persistence.Configurations;

public sealed class CrossDockHistoryEntryConfiguration : IEntityTypeConfiguration<CrossDockHistoryEntry>
{
    public void Configure(EntityTypeBuilder<CrossDockHistoryEntry> builder)
    {
        builder.ToTable("CrossDockHistoryEntry");
        builder.HasKey(h => h.Id);

        builder.Property(h => h.CrossDockTaskId).IsRequired();
        builder.Property(h => h.EventType).HasMaxLength(50).IsRequired();
        builder.Property(h => h.Detail).HasMaxLength(1000).IsRequired();
        builder.Property(h => h.OccurredAt).IsRequired();
        builder.Property(h => h.ActorId);

        builder.HasIndex(h => h.CrossDockTaskId).HasDatabaseName("IX_CrossDockHistoryEntry_CrossDockTaskId");
    }
}
