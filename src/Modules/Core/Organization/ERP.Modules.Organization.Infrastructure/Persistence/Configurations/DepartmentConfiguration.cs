using ERP.Modules.Organization.Domain.Departments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Organization.Infrastructure.Persistence.Configurations;

public sealed class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("Department");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.TenantId).IsRequired();
        builder.Property(d => d.CompanyId).IsRequired();
        builder.Property(d => d.Code).HasMaxLength(50).IsRequired();
        builder.Property(d => d.Name).HasMaxLength(200).IsRequired();
        builder.Property(d => d.Status).HasConversion<int>().IsRequired();

        builder.Property(d => d.CreatedAt).IsRequired();
        builder.Property(d => d.CreatedBy).IsRequired();
        builder.Property(d => d.RowVersion).IsRowVersion().IsRequired(false);

        // Self-referencing FK deliberately not declared - ParentDepartmentId is a plain scalar so
        // EF does not attempt to build a hierarchical navigation graph we do not otherwise use.
        builder.Property(d => d.ParentDepartmentId);
        builder.Property(d => d.ManagerId);

        builder.HasIndex(d => new { d.CompanyId, d.Code }).IsUnique().HasDatabaseName("UX_Department_Company_Code");
        builder.HasIndex(d => d.CompanyId).HasDatabaseName("IX_Department_CompanyId");
        builder.HasIndex(d => d.ParentDepartmentId).HasDatabaseName("IX_Department_ParentDepartmentId");

        builder.HasQueryFilter(d => d.DeletedAt == null);
    }
}
