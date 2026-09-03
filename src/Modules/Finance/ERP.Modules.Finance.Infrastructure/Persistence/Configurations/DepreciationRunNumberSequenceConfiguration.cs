using ERP.Modules.Finance.Infrastructure.Persistence.Sequences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class DepreciationRunNumberSequenceConfiguration : IEntityTypeConfiguration<DepreciationRunNumberSequence>
{
    public void Configure(EntityTypeBuilder<DepreciationRunNumberSequence> builder)
    {
        builder.ToTable("DepreciationRunNumberSequence");
        builder.HasKey(s => new { s.CompanyId, s.Year });
        builder.Property(s => s.LastNumber).IsRequired();
    }
}
