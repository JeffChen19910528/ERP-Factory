using ERP.Modules.Permission.Domain.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Permission.Infrastructure.Persistence.Configurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Role");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.TenantId).IsRequired();
        builder.Property(r => r.Code).HasMaxLength(50).IsRequired();
        builder.Property(r => r.Name).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Description).HasMaxLength(1000);
        builder.Property(r => r.IsSystemRole).IsRequired();
        builder.Property(r => r.Status).HasConversion<int>().IsRequired();

        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.CreatedBy).IsRequired();
        builder.Property(r => r.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(r => new { r.TenantId, r.Code }).IsUnique().HasDatabaseName("UX_Role_Tenant_Code");
        builder.HasIndex(r => r.TenantId).HasDatabaseName("IX_Role_TenantId");
        builder.HasIndex(r => r.Status).HasDatabaseName("IX_Role_Status");

        builder.HasQueryFilter(r => r.DeletedAt == null);

        builder.OwnsMany(r => r.Permissions, permission =>
        {
            permission.ToTable("RolePermission");
            permission.WithOwner().HasForeignKey("RoleId");
            permission.HasKey(p => p.Id);
            permission.Property(p => p.PermissionCode).HasMaxLength(150).IsRequired();
            permission.Property(p => p.GrantedAt).IsRequired();
            permission.Property(p => p.GrantedBy).IsRequired();
            permission.HasIndex("RoleId", nameof(RolePermission.PermissionCode)).IsUnique().HasDatabaseName("UX_RolePermission_Role_Code");
        });
        builder.Navigation(r => r.Permissions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
