using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ERP.Modules.Purchase.Infrastructure.Persistence.Sequences;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Configurations;

public sealed class PurchaseOrderNumberSequenceConfiguration : IEntityTypeConfiguration<PurchaseOrderNumberSequence>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderNumberSequence> builder)
    {
        builder.ToTable("PurchaseOrderNumberSequence");
        builder.HasKey(s => s.CompanyId);
        builder.Property(s => s.LastNumber).IsRequired();
    }
}
