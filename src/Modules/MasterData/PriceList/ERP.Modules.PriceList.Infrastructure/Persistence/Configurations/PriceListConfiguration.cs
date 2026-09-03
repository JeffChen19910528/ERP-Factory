using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PriceListEntity = global::ERP.Modules.PriceList.Domain.PriceLists.PriceList;
using PriceListItem = global::ERP.Modules.PriceList.Domain.PriceLists.PriceListItem;

namespace ERP.Modules.PriceList.Infrastructure.Persistence.Configurations;

public sealed class PriceListConfiguration : IEntityTypeConfiguration<PriceListEntity>
{
    public void Configure(EntityTypeBuilder<PriceListEntity> builder)
    {
        builder.ToTable("PriceList");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.TenantId).IsRequired();
        builder.Property(p => p.CompanyId).IsRequired();
        builder.Property(p => p.Code).HasMaxLength(50).IsRequired();
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Type).HasConversion<int>().IsRequired();
        builder.Property(p => p.CurrencyId).IsRequired();
        builder.Property(p => p.Status).HasConversion<int>().IsRequired();
        builder.Property(p => p.EffectiveFrom).IsRequired();
        builder.Property(p => p.EffectiveTo);

        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.CreatedBy).IsRequired();
        builder.Property(p => p.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(p => new { p.CompanyId, p.Code }).IsUnique().HasDatabaseName("UX_PriceList_Company_Code");
        builder.HasIndex(p => p.TenantId).HasDatabaseName("IX_PriceList_TenantId");
        builder.HasIndex(p => p.Status).HasDatabaseName("IX_PriceList_Status");

        builder.HasQueryFilter(p => p.DeletedAt == null);

        builder.OwnsMany(p => p.Items, item =>
        {
            item.ToTable("PriceListItem");
            item.WithOwner().HasForeignKey("PriceListId");
            item.HasKey(i => i.Id);
            item.Property(i => i.ProductId).IsRequired();
            item.Property(i => i.UnitPrice).HasColumnType("decimal(18,4)").IsRequired();
            item.Property(i => i.MinQuantity).HasColumnType("decimal(18,6)").IsRequired();
            item.HasIndex("PriceListId", nameof(PriceListItem.ProductId), nameof(PriceListItem.MinQuantity))
                .IsUnique()
                .HasDatabaseName("UX_PriceListItem_List_Product_MinQty");
        });
        builder.Navigation(p => p.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
