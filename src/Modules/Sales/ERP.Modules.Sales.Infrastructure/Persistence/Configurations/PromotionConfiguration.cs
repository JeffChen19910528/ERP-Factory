using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PromotionEntity = global::ERP.Modules.Sales.Domain.Promotions.Promotion;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Configurations;

public sealed class PromotionConfiguration : IEntityTypeConfiguration<PromotionEntity>
{
    public void Configure(EntityTypeBuilder<PromotionEntity> builder)
    {
        builder.ToTable("Promotion");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.CompanyId).IsRequired();
        builder.Property(p => p.Code).HasMaxLength(64).IsRequired();
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.PromotionType).HasConversion<int>().IsRequired();
        builder.Property(p => p.DiscountValue).HasColumnType("decimal(18,4)");
        builder.Property(p => p.BuyQuantity);
        builder.Property(p => p.GetQuantity);
        builder.Property(p => p.EffectiveFrom).IsRequired();
        builder.Property(p => p.EffectiveTo);
        builder.Property(p => p.Priority).IsRequired();
        builder.Property(p => p.CustomerIdsCsv).HasColumnName("CustomerIdsCsv").HasMaxLength(4000);
        builder.Property(p => p.CustomerCategory).HasMaxLength(100);
        builder.Property(p => p.ProductIdsCsv).HasColumnName("ProductIdsCsv").HasMaxLength(4000);
        builder.Property(p => p.ProductCategory).HasMaxLength(100);
        builder.Property(p => p.Status).HasConversion<int>().IsRequired();
        builder.Property(p => p.Version).IsRequired();
        builder.Property(p => p.PreviousVersionId);
        builder.Property(p => p.RuleDefinitionId);

        // CustomerIds/ProductIds are computed, CSV-backed read-only projections (not their own columns) -
        // see Promotion.cs's own doc comment on CustomerIdsCsv/ProductIdsCsv for the rationale.
        builder.Ignore(p => p.CustomerIds);
        builder.Ignore(p => p.ProductIds);

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.CreatedBy).IsRequired();
        builder.Property(p => p.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(p => p.TenantId).HasDatabaseName("IX_Promotion_TenantId");
        builder.HasIndex(p => p.Code).HasDatabaseName("IX_Promotion_Code");
        builder.HasIndex(p => p.Status).HasDatabaseName("IX_Promotion_Status");
        builder.HasIndex(p => p.RuleDefinitionId).HasDatabaseName("IX_Promotion_RuleDefinitionId");
        builder.HasIndex(p => p.PreviousVersionId).HasDatabaseName("IX_Promotion_PreviousVersionId");

        builder.HasQueryFilter(p => p.DeletedAt == null);
    }
}
