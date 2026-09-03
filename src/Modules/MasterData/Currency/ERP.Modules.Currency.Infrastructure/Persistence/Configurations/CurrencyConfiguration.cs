using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CurrencyEntity = global::ERP.Modules.Currency.Domain.Currencies.Currency;
using CurrencyExchangeRate = global::ERP.Modules.Currency.Domain.Currencies.CurrencyExchangeRate;

namespace ERP.Modules.Currency.Infrastructure.Persistence.Configurations;

public sealed class CurrencyConfiguration : IEntityTypeConfiguration<CurrencyEntity>
{
    public void Configure(EntityTypeBuilder<CurrencyEntity> builder)
    {
        builder.ToTable("Currency");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.Code).HasMaxLength(3).IsRequired();
        builder.Property(c => c.Name).HasMaxLength(100).IsRequired();
        builder.Property(c => c.Symbol).HasMaxLength(5).IsRequired();
        builder.Property(c => c.DecimalPlaces).IsRequired();
        builder.Property(c => c.Status).HasConversion<int>().IsRequired();

        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.CreatedBy).IsRequired();
        builder.Property(c => c.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(c => new { c.TenantId, c.Code }).IsUnique().HasDatabaseName("UX_Currency_Tenant_Code");
        builder.HasIndex(c => c.Status).HasDatabaseName("IX_Currency_Status");

        builder.HasQueryFilter(c => c.DeletedAt == null);

        builder.OwnsMany(c => c.ExchangeRates, rate =>
        {
            rate.ToTable("CurrencyExchangeRate");
            rate.WithOwner().HasForeignKey("CurrencyId");
            rate.HasKey(r => r.Id);
            rate.Property(r => r.EffectiveDate).IsRequired();
            rate.Property(r => r.Rate).HasColumnType("decimal(18,8)").IsRequired();
            rate.HasIndex("CurrencyId", nameof(CurrencyExchangeRate.EffectiveDate)).IsUnique().HasDatabaseName("UX_CurrencyExchangeRate_Currency_Date");
        });
        builder.Navigation(c => c.ExchangeRates).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
