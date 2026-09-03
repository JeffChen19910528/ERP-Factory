using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ERP.Modules.Purchase.Infrastructure.Persistence.Sequences;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Configurations;

public sealed class SupplierQuotationNumberSequenceConfiguration : IEntityTypeConfiguration<SupplierQuotationNumberSequence>
{
    public void Configure(EntityTypeBuilder<SupplierQuotationNumberSequence> builder)
    {
        builder.ToTable("SupplierQuotationNumberSequence");
        builder.HasKey(s => s.CompanyId);
        builder.Property(s => s.LastNumber).IsRequired();
    }
}
