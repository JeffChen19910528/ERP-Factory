using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BarcodeTemplateAggregate = global::ERP.Modules.Barcode.Domain.Templates.BarcodeTemplate;

namespace ERP.Modules.Barcode.Infrastructure.Persistence.Configurations;

public sealed class BarcodeTemplateConfiguration : IEntityTypeConfiguration<BarcodeTemplateAggregate>
{
    public void Configure(EntityTypeBuilder<BarcodeTemplateAggregate> builder)
    {
        builder.ToTable("BarcodeTemplate");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.TenantId).IsRequired();
        builder.Property(t => t.CompanyId).IsRequired();
        builder.Property(t => t.Name).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Symbology).HasConversion<int>().IsRequired();
        builder.Property(t => t.FormatPattern).HasMaxLength(500);
        builder.Property(t => t.Status).HasConversion<int>().IsRequired();
        builder.Property(t => t.Remark).HasMaxLength(1000);

        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.CreatedBy).IsRequired();
        builder.Property(t => t.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(t => t.TenantId).HasDatabaseName("IX_BarcodeTemplate_TenantId");
        builder.HasIndex(t => new { t.CompanyId, t.Name }).HasDatabaseName("IX_BarcodeTemplate_Company_Name");
        builder.HasIndex(t => t.Symbology).HasDatabaseName("IX_BarcodeTemplate_Symbology");
        builder.HasIndex(t => t.Status).HasDatabaseName("IX_BarcodeTemplate_Status");

        builder.HasQueryFilter(t => t.DeletedAt == null);

        builder.OwnsMany(t => t.Gs1Elements, element =>
        {
            element.ToTable("Gs1ElementDefinition");
            element.WithOwner().HasForeignKey("BarcodeTemplateId");
            element.HasKey(e => e.Id);
            element.Property(e => e.ApplicationIdentifier).HasMaxLength(4).IsRequired();
            element.Property(e => e.FieldName).HasMaxLength(100).IsRequired();
            element.Property(e => e.Order).IsRequired();
            element.Property(e => e.IsFixedLength).IsRequired();
            element.Property(e => e.FixedLength);

            element.HasIndex("BarcodeTemplateId").HasDatabaseName("IX_Gs1ElementDefinition_BarcodeTemplateId");
        });
        builder.Navigation(t => t.Gs1Elements).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
