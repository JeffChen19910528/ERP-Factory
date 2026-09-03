using ERP.Modules.Finance.Infrastructure.Persistence.Sequences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class RevaluationRunNumberSequenceConfiguration : IEntityTypeConfiguration<RevaluationRunNumberSequence>
{
    public void Configure(EntityTypeBuilder<RevaluationRunNumberSequence> builder)
    {
        builder.ToTable("RevaluationRunNumberSequence");
        builder.HasKey(s => new { s.CompanyId, s.Year });
        builder.Property(s => s.LastNumber).IsRequired();
    }
}
