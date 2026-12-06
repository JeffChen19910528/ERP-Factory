using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProductEntity = global::ERP.Modules.Product.Domain.Products.Product;

namespace ERP.Modules.Product.Infrastructure.Persistence.Configurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<ProductEntity>
{
    public void Configure(EntityTypeBuilder<ProductEntity> builder)
    {
        builder.ToTable("Product");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.CompanyId).IsRequired();
        builder.Property(p => p.Code).HasMaxLength(50).IsRequired();
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Description).HasMaxLength(1000);
        builder.Property(p => p.Type).HasConversion<int>().IsRequired();
        builder.Property(p => p.Status).HasConversion<int>().IsRequired();
        builder.Property(p => p.StandardCost).HasColumnType("decimal(18,4)").IsRequired();
        builder.Property(p => p.IsSaleable).IsRequired();
        builder.Property(p => p.IsPurchasable).IsRequired();
        builder.Property(p => p.TrackInventory).IsRequired();

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.CreatedBy).IsRequired();
        builder.Property(p => p.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(p => new { p.CompanyId, p.Code }).IsUnique().HasDatabaseName("UX_Product_Company_Code");
        builder.HasIndex(p => p.TenantId).HasDatabaseName("IX_Product_TenantId");
        // Backs the default list sort (ORDER BY Name) per company - without it every page is a full sort of the company's rows.
        builder.HasIndex(p => new { p.CompanyId, p.Name }).HasDatabaseName("IX_Product_Company_Name");
        builder.HasIndex(p => p.Status).HasDatabaseName("IX_Product_Status");

        builder.HasQueryFilter(p => p.DeletedAt == null);

        builder.OwnsMany(p => p.AlternateCodes, code =>
        {
            code.ToTable("ProductAlternateCode");
            code.WithOwner().HasForeignKey("ProductId");
            code.HasKey(c => c.Id);
            code.Property(c => c.Type).HasConversion<int>().IsRequired();
            code.Property(c => c.Value).HasMaxLength(100).IsRequired();
            code.HasIndex(c => c.Value).HasDatabaseName("IX_ProductAlternateCode_Value");
        });
        builder.Navigation(p => p.AlternateCodes).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
