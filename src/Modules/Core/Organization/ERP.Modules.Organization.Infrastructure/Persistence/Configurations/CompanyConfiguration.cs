using ERP.Modules.Organization.Domain.Companies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Organization.Infrastructure.Persistence.Configurations;

public sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Company");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.Code).HasMaxLength(20).IsRequired();
        builder.Property(c => c.Name).HasMaxLength(200).IsRequired();
        builder.Property(c => c.ShortName).HasMaxLength(50);
        builder.Property(c => c.EnglishName).HasMaxLength(200);
        builder.Property(c => c.LegalName).HasMaxLength(200);
        builder.Property(c => c.BusinessNumber).HasMaxLength(50).IsRequired();
        builder.Property(c => c.TaxNumber).HasMaxLength(50).IsRequired();
        builder.Property(c => c.Status).HasConversion<int>().IsRequired();

        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.CreatedBy).IsRequired();
        builder.Property(c => c.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(c => c.Code).IsUnique().HasDatabaseName("UX_Company_Code");
        builder.HasIndex(c => c.BusinessNumber).IsUnique().HasDatabaseName("UX_Company_BusinessNumber");
        builder.HasIndex(c => c.TaxNumber).IsUnique().HasDatabaseName("UX_Company_TaxNumber");
        builder.HasIndex(c => c.TenantId).HasDatabaseName("IX_Company_TenantId");
        builder.HasIndex(c => c.Status).HasDatabaseName("IX_Company_Status");

        builder.HasQueryFilter(c => c.DeletedAt == null);

        builder.OwnsMany(c => c.Addresses, address =>
        {
            address.ToTable("CompanyAddress");
            address.WithOwner().HasForeignKey("CompanyId");
            address.HasKey(a => a.Id);
            address.Property(a => a.Line1).HasMaxLength(200).IsRequired();
            address.Property(a => a.Line2).HasMaxLength(200);
            address.Property(a => a.City).HasMaxLength(100).IsRequired();
            address.Property(a => a.State).HasMaxLength(100);
            address.Property(a => a.PostalCode).HasMaxLength(20).IsRequired();
            address.Property(a => a.CountryCode).HasMaxLength(2).IsRequired();
            address.Property(a => a.IsPrimary).IsRequired();
        });
        builder.Navigation(c => c.Addresses).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(c => c.Settings, setting =>
        {
            setting.ToTable("CompanySetting");
            setting.WithOwner().HasForeignKey("CompanyId");
            setting.HasKey(s => s.Id);
            setting.Property(s => s.Key).HasMaxLength(100).IsRequired();
            setting.Property(s => s.Value).HasMaxLength(1000).IsRequired();
            setting.HasIndex("CompanyId", nameof(CompanySetting.Key)).IsUnique().HasDatabaseName("UX_CompanySetting_Company_Key");
        });
        builder.Navigation(c => c.Settings).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
