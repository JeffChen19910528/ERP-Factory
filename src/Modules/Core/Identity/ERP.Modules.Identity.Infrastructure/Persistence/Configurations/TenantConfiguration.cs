using ERP.Modules.Identity.Domain.Tenants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Identity.Infrastructure.Persistence.Configurations;

public sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> builder)
    {
        builder.ToTable("Tenant");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Code).HasMaxLength(20).IsRequired();
        builder.Property(t => t.Name).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Status).HasConversion<int>().IsRequired();

        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.CreatedBy).IsRequired();

        // SQL Server auto-populates rowversion on every insert/update regardless of nullability;
        // left nullable here so non-SQL Server test providers (SQLite) that lack this native
        // auto-generation feature don't reject the row with a NOT NULL violation.
        builder.Property(t => t.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(t => t.Code).IsUnique().HasDatabaseName("UX_Tenant_Code");

        builder.HasQueryFilter(t => t.DeletedAt == null);
    }
}
