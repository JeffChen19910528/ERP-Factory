using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ERP.Modules.Purchase.Infrastructure.Persistence.Sequences;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Configurations;

public sealed class GoodsReceiptNumberSequenceConfiguration : IEntityTypeConfiguration<GoodsReceiptNumberSequence>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptNumberSequence> builder)
    {
        builder.ToTable("GoodsReceiptNumberSequence");
        builder.HasKey(s => s.CompanyId);
        builder.Property(s => s.LastNumber).IsRequired();
    }
}
