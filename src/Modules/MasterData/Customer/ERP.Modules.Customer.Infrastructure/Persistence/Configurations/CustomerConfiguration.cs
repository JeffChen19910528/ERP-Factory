using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CustomerEntity = global::ERP.Modules.Customer.Domain.Customers.Customer;
using CustomerAddress = global::ERP.Modules.Customer.Domain.Customers.CustomerAddress;
using CustomerContact = global::ERP.Modules.Customer.Domain.Customers.CustomerContact;

namespace ERP.Modules.Customer.Infrastructure.Persistence.Configurations;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<CustomerEntity>
{
    public void Configure(EntityTypeBuilder<CustomerEntity> builder)
    {
        builder.ToTable("Customer");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.CompanyId).IsRequired();
        builder.Property(c => c.Code).HasMaxLength(50).IsRequired();
        builder.Property(c => c.Name).HasMaxLength(200).IsRequired();
        builder.Property(c => c.ShortName).HasMaxLength(50);
        builder.Property(c => c.Type).HasConversion<int>().IsRequired();
        builder.Property(c => c.Category).HasConversion<int>().IsRequired();
        builder.Property(c => c.TaxNumber).HasMaxLength(50);
        builder.Property(c => c.BusinessNumber).HasMaxLength(50);
        builder.Property(c => c.Status).HasConversion<int>().IsRequired();
        builder.Property(c => c.CreditLimit).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(c => c.CreditRating).HasConversion<int>().IsRequired();
        builder.Property(c => c.BlockedReason).HasMaxLength(500);

        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.CreatedBy).IsRequired();
        builder.Property(c => c.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(c => new { c.CompanyId, c.Code }).IsUnique().HasDatabaseName("UX_Customer_Company_Code");
        builder.HasIndex(c => c.TenantId).HasDatabaseName("IX_Customer_TenantId");
        // Backs the default list sort (ORDER BY Name) per company - without it every page is a full sort of the company's rows.
        builder.HasIndex(c => new { c.CompanyId, c.Name }).HasDatabaseName("IX_Customer_Company_Name");
        builder.HasIndex(c => c.Status).HasDatabaseName("IX_Customer_Status");

        builder.HasQueryFilter(c => c.DeletedAt == null);

        builder.OwnsMany(c => c.Addresses, address =>
        {
            address.ToTable("CustomerAddress");
            address.WithOwner().HasForeignKey("CustomerId");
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
        builder.Navigation(c => c.Addresses).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(c => c.Contacts, contact =>
        {
            contact.ToTable("CustomerContact");
            contact.WithOwner().HasForeignKey("CustomerId");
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
        builder.Navigation(c => c.Contacts).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
