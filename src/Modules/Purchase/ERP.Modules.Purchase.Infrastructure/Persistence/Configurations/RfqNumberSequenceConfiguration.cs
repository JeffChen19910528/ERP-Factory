using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ERP.Modules.Purchase.Infrastructure.Persistence.Sequences;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Configurations;

public sealed class RfqNumberSequenceConfiguration : IEntityTypeConfiguration<RfqNumberSequence>
{
    public void Configure(EntityTypeBuilder<RfqNumberSequence> builder)
    {
        builder.ToTable("RfqNumberSequence");
        builder.HasKey(s => s.CompanyId);
        builder.Property(s => s.LastNumber).IsRequired();
    }
}
