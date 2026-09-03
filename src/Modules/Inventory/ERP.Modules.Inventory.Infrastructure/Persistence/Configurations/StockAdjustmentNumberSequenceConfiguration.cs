using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ERP.Modules.Inventory.Infrastructure.Persistence.Sequences;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class StockAdjustmentNumberSequenceConfiguration : IEntityTypeConfiguration<StockAdjustmentNumberSequence>
{
    public void Configure(EntityTypeBuilder<StockAdjustmentNumberSequence> builder)
    {
        builder.ToTable("StockAdjustmentNumberSequence");
        builder.HasKey(s => s.CompanyId);
        builder.Property(s => s.LastNumber).IsRequired();
    }
}
