using ERP.Modules.Finance.Infrastructure.Persistence.Sequences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class TaxSettlementNumberSequenceConfiguration : IEntityTypeConfiguration<TaxSettlementNumberSequence>
{
    public void Configure(EntityTypeBuilder<TaxSettlementNumberSequence> builder)
    {
        builder.ToTable("TaxSettlementNumberSequence");
        builder.HasKey(s => new { s.CompanyId, s.Year });
        builder.Property(s => s.LastNumber).IsRequired();
    }
}
