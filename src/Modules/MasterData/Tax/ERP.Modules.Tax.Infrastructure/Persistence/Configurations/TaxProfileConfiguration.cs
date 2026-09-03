using ERP.Modules.Tax.Domain.TaxProfiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Configurations;

public sealed class TaxProfileConfiguration : IEntityTypeConfiguration<TaxProfile>
{
    public void Configure(EntityTypeBuilder<TaxProfile> builder)
    {
        builder.ToTable("TaxProfile");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TenantId).IsRequired();
        builder.Property(t => t.CompanyId).IsRequired();
        builder.Property(t => t.Code).HasMaxLength(50).IsRequired();
        builder.Property(t => t.Name).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Type).HasConversion<int>().IsRequired();
        builder.Property(t => t.Status).HasConversion<int>().IsRequired();

        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.CreatedBy).IsRequired();
        builder.Property(t => t.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(t => new { t.CompanyId, t.Code }).IsUnique().HasDatabaseName("UX_TaxProfile_Company_Code");
        builder.HasIndex(t => t.TenantId).HasDatabaseName("IX_TaxProfile_TenantId");
        builder.HasIndex(t => t.Status).HasDatabaseName("IX_TaxProfile_Status");

        builder.HasQueryFilter(t => t.DeletedAt == null);

        builder.OwnsMany(t => t.Rates, rate =>
        {
            rate.ToTable("TaxRate");
            rate.WithOwner().HasForeignKey("TaxProfileId");
            rate.HasKey(r => r.Id);
            rate.Property(r => r.Rate).HasColumnType("decimal(5,2)").IsRequired();
            rate.Property(r => r.EffectiveDate).IsRequired();
            rate.HasIndex("TaxProfileId", nameof(TaxRate.EffectiveDate)).IsUnique().HasDatabaseName("UX_TaxRate_Profile_EffectiveDate");
        });
        builder.Navigation(t => t.Rates).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
