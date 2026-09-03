using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ERP.Modules.Inventory.Infrastructure.Persistence.Sequences;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class CycleCountNumberSequenceConfiguration : IEntityTypeConfiguration<CycleCountNumberSequence>
{
    public void Configure(EntityTypeBuilder<CycleCountNumberSequence> builder)
    {
        builder.ToTable("CycleCountNumberSequence");
        builder.HasKey(s => s.CompanyId);
        builder.Property(s => s.LastNumber).IsRequired();
    }
}
