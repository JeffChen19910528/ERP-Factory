using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ERP.Modules.Purchase.Infrastructure.Persistence.Sequences;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Configurations;

public sealed class PurchaseReturnNumberSequenceConfiguration : IEntityTypeConfiguration<PurchaseReturnNumberSequence>
{
    public void Configure(EntityTypeBuilder<PurchaseReturnNumberSequence> builder)
    {
        builder.ToTable("PurchaseReturnNumberSequence");
        builder.HasKey(s => s.CompanyId);
        builder.Property(s => s.LastNumber).IsRequired();
    }
}
