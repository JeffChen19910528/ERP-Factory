using ERP.Modules.Finance.Infrastructure.Persistence.Sequences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class TaxPostingNumberSequenceConfiguration : IEntityTypeConfiguration<TaxPostingNumberSequence>
{
    public void Configure(EntityTypeBuilder<TaxPostingNumberSequence> builder)
    {
        builder.ToTable("TaxPostingNumberSequence");
        builder.HasKey(s => new { s.CompanyId, s.Year });
        builder.Property(s => s.LastNumber).IsRequired();
    }
}
