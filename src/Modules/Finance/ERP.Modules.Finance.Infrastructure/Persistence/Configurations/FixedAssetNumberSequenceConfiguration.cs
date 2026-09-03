using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ERP.Modules.Finance.Infrastructure.Persistence.Sequences;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class FixedAssetNumberSequenceConfiguration : IEntityTypeConfiguration<FixedAssetNumberSequence>
{
    public void Configure(EntityTypeBuilder<FixedAssetNumberSequence> builder)
    {
        builder.ToTable("FixedAssetNumberSequence");
        builder.HasKey(s => new { s.CompanyId, s.Year });
        builder.Property(s => s.LastNumber).IsRequired();
    }
}
