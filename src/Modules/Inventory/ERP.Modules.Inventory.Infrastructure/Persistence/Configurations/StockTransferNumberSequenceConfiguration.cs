using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ERP.Modules.Inventory.Infrastructure.Persistence.Sequences;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.Configurations;

public sealed class StockTransferNumberSequenceConfiguration : IEntityTypeConfiguration<StockTransferNumberSequence>
{
    public void Configure(EntityTypeBuilder<StockTransferNumberSequence> builder)
    {
        builder.ToTable("StockTransferNumberSequence");
        builder.HasKey(s => s.CompanyId);
        builder.Property(s => s.LastNumber).IsRequired();
    }
}
