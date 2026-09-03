using ERP.SharedKernel.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CustomerPriceEntity = global::ERP.Modules.Sales.Domain.CustomerPrices.CustomerPrice;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Configurations;

public sealed class CustomerPriceConfiguration : IEntityTypeConfiguration<CustomerPriceEntity>
{
    public void Configure(EntityTypeBuilder<CustomerPriceEntity> builder)
    {
        builder.ToTable("CustomerPrice");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.CompanyId).IsRequired();
        builder.Property(c => c.CustomerId).IsRequired();
        builder.Property(c => c.ProductId).IsRequired();
        builder.Property(c => c.CurrencyId).IsRequired();
        builder.Property(c => c.PricingType).HasConversion<int>().IsRequired();
        builder.Property(c => c.UnitPrice).HasColumnType("decimal(18,4)");
        builder.Property(c => c.DiscountPercentage)
            .HasConversion(p => p == null ? (decimal?)null : p.Value, v => v == null ? null : Percentage.Create(v.Value))
            .HasColumnType("decimal(5,2)");
        builder.Property(c => c.MinQuantity).IsRequired();
        builder.Property(c => c.EffectiveFrom).IsRequired();
        builder.Property(c => c.EffectiveTo);
        builder.Property(c => c.Priority).IsRequired();
        builder.Property(c => c.Status).HasConversion<int>().IsRequired();
        builder.Property(c => c.RuleDefinitionId);

        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.CreatedBy).IsRequired();
        builder.Property(c => c.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(c => c.TenantId).HasDatabaseName("IX_CustomerPrice_TenantId");
        builder.HasIndex(c => new { c.CustomerId, c.ProductId }).HasDatabaseName("IX_CustomerPrice_Customer_Product");
        builder.HasIndex(c => new { c.CustomerId, c.ProductId, c.CurrencyId, c.MinQuantity })
            .HasDatabaseName("IX_CustomerPrice_Customer_Product_Currency_MinQuantity");
        builder.HasIndex(c => c.Status).HasDatabaseName("IX_CustomerPrice_Status");
        builder.HasIndex(c => c.RuleDefinitionId).HasDatabaseName("IX_CustomerPrice_RuleDefinitionId");

        builder.HasQueryFilter(c => c.DeletedAt == null);
    }
}
