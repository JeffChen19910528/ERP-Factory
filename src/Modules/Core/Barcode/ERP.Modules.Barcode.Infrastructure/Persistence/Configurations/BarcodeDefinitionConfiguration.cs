using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using BarcodeDefinitionAggregate = global::ERP.Modules.Barcode.Domain.Definitions.BarcodeDefinition;

namespace ERP.Modules.Barcode.Infrastructure.Persistence.Configurations;

public sealed class BarcodeDefinitionConfiguration : IEntityTypeConfiguration<BarcodeDefinitionAggregate>
{
    public void Configure(EntityTypeBuilder<BarcodeDefinitionAggregate> builder)
    {
        builder.ToTable("BarcodeDefinition");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.TenantId).IsRequired();
        builder.Property(d => d.CompanyId).IsRequired();
        builder.Property(d => d.EntityType).HasMaxLength(150).IsRequired();
        builder.Property(d => d.BarcodeTemplateId).IsRequired();
        builder.Property(d => d.IsDefault).IsRequired();

        builder.Property(d => d.CreatedAt).IsRequired();
        builder.Property(d => d.CreatedBy).IsRequired();
        builder.Property(d => d.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(d => d.TenantId).HasDatabaseName("IX_BarcodeDefinition_TenantId");
        builder.HasIndex(d => new { d.CompanyId, d.EntityType }).HasDatabaseName("IX_BarcodeDefinition_Company_EntityType");
        builder.HasIndex(d => d.BarcodeTemplateId).HasDatabaseName("IX_BarcodeDefinition_BarcodeTemplateId");

        builder.HasQueryFilter(d => d.DeletedAt == null);
    }
}
