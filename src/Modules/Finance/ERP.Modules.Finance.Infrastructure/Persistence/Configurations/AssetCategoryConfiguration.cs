using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using AssetCategoryAggregate = global::ERP.Modules.Finance.Domain.FixedAssets.AssetCategory;

namespace ERP.Modules.Finance.Infrastructure.Persistence.Configurations;

public sealed class AssetCategoryConfiguration : IEntityTypeConfiguration<AssetCategoryAggregate>
{
    public void Configure(EntityTypeBuilder<AssetCategoryAggregate> builder)
    {
        builder.ToTable("AssetCategory");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.TenantId).IsRequired();
        builder.Property(c => c.CompanyId).IsRequired();
        builder.Property(c => c.CategoryCode).HasMaxLength(50).IsRequired();
        builder.Property(c => c.CategoryName).HasMaxLength(200).IsRequired();
        builder.Property(c => c.AssetClass).HasConversion<int>().IsRequired();
        builder.Property(c => c.AssetAccountId).IsRequired();
        builder.Property(c => c.AccumulatedDepreciationAccountId);
        builder.Property(c => c.DepreciationExpenseAccountId);
        builder.Property(c => c.DefaultUsefulLifeMonths);
        builder.Property(c => c.Status).HasConversion<int>().IsRequired();

        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.CreatedBy).IsRequired();
        builder.Property(c => c.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(c => c.TenantId).HasDatabaseName("IX_AssetCategory_TenantId");
        builder.HasIndex(c => c.CompanyId).HasDatabaseName("IX_AssetCategory_CompanyId");
        builder.HasIndex(c => c.Status).HasDatabaseName("IX_AssetCategory_Status");
        builder.HasIndex(c => new { c.CompanyId, c.CategoryCode }).IsUnique().HasDatabaseName("IX_AssetCategory_CompanyId_CategoryCode");

        builder.HasQueryFilter(c => c.DeletedAt == null);
    }
}
