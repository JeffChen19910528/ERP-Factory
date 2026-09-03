using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaxAccountMappingAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxAccountMapping;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class TaxAccountMappingConfiguration : IEntityTypeConfiguration<TaxAccountMappingAggregate>
{
    public void Configure(EntityTypeBuilder<TaxAccountMappingAggregate> builder)
    {
        builder.ToTable("TaxAccountMapping");
        builder.HasKey(m => m.Id);

        builder.Property(m => m.TenantId).IsRequired();
        builder.Property(m => m.CompanyId).IsRequired();
        builder.Property(m => m.TaxProfileId).IsRequired();
        builder.Property(m => m.Direction).HasConversion<int>().IsRequired();
        builder.Property(m => m.AccountId).IsRequired();
        builder.Property(m => m.IsActive).IsRequired();

        builder.Property(m => m.CreatedAt).IsRequired();
        builder.Property(m => m.CreatedBy).IsRequired();
        builder.Property(m => m.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(m => m.TenantId).HasDatabaseName("IX_TaxAccountMapping_TenantId");
        builder.HasIndex(m => m.CompanyId).HasDatabaseName("IX_TaxAccountMapping_CompanyId");
        builder.HasIndex(m => new { m.CompanyId, m.TaxProfileId, m.Direction })
            .IsUnique()
            .HasDatabaseName("UX_TaxAccountMapping_Company_TaxProfile_Direction");

        builder.HasQueryFilter(m => m.DeletedAt == null);
    }
}
