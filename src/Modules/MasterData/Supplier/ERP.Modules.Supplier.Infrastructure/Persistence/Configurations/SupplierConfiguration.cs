using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SupplierEntity = global::ERP.Modules.Supplier.Domain.Suppliers.Supplier;

namespace ERP.Modules.Supplier.Infrastructure.Persistence.Configurations;

public sealed class SupplierConfiguration : IEntityTypeConfiguration<SupplierEntity>
{
    public void Configure(EntityTypeBuilder<SupplierEntity> builder)
    {
        builder.ToTable("Supplier");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.TenantId).IsRequired();
        builder.Property(s => s.CompanyId).IsRequired();
        builder.Property(s => s.Code).HasMaxLength(50).IsRequired();
        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();
        builder.Property(s => s.ShortName).HasMaxLength(50);
        builder.Property(s => s.Type).HasConversion<int>().IsRequired();
        builder.Property(s => s.Category).HasConversion<int>().IsRequired();
        builder.Property(s => s.TaxNumber).HasMaxLength(50);
        builder.Property(s => s.BusinessNumber).HasMaxLength(50);
        builder.Property(s => s.Status).HasConversion<int>().IsRequired();
        builder.Property(s => s.PaymentTermDays).IsRequired();
        builder.Property(s => s.Rating).HasConversion<int>().IsRequired();
        builder.Property(s => s.BlockedReason).HasMaxLength(500);

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.CreatedBy).IsRequired();
        builder.Property(s => s.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(s => new { s.CompanyId, s.Code }).IsUnique().HasDatabaseName("UX_Supplier_Company_Code");
        builder.HasIndex(s => s.TenantId).HasDatabaseName("IX_Supplier_TenantId");
        // Backs the default list sort (ORDER BY Name) per company - without it every page is a full sort of the company's rows.
        builder.HasIndex(s => new { s.CompanyId, s.Name }).HasDatabaseName("IX_Supplier_Company_Name");
        builder.HasIndex(s => s.Status).HasDatabaseName("IX_Supplier_Status");

        builder.HasQueryFilter(s => s.DeletedAt == null);

        builder.OwnsMany(s => s.Addresses, address =>
        {
            address.ToTable("SupplierAddress");
            address.WithOwner().HasForeignKey("SupplierId");
            address.HasKey(a => a.Id);
            address.Property(a => a.Type).HasConversion<int>().IsRequired();
            address.Property(a => a.Line1).HasMaxLength(200).IsRequired();
            address.Property(a => a.Line2).HasMaxLength(200);
            address.Property(a => a.City).HasMaxLength(100).IsRequired();
            address.Property(a => a.State).HasMaxLength(100);
            address.Property(a => a.PostalCode).HasMaxLength(20).IsRequired();
            address.Property(a => a.CountryCode).HasMaxLength(2).IsRequired();
            address.Property(a => a.IsPrimary).IsRequired();
        });
        builder.Navigation(s => s.Addresses).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(s => s.Contacts, contact =>
        {
            contact.ToTable("SupplierContact");
            contact.WithOwner().HasForeignKey("SupplierId");
            contact.HasKey(x => x.Id);
            contact.Property(x => x.Name).HasMaxLength(200).IsRequired();
            contact.Property(x => x.Title).HasMaxLength(100);
            contact.Property(x => x.Phone).HasMaxLength(30);
            contact.Property(x => x.IsPrimary).IsRequired();

            contact.OwnsOne(x => x.Email, email =>
            {
                email.Property(e => e.Value).HasColumnName("Email").HasMaxLength(320);
            });
        });
        builder.Navigation(s => s.Contacts).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
