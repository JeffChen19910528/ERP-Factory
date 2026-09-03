using ERP.Modules.Identity.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Identity.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("User");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.TenantId).IsRequired();
        builder.Property(u => u.UserName).HasMaxLength(50).IsRequired();
        builder.Property(u => u.DisplayName).HasMaxLength(200).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(500).IsRequired();
        builder.Property(u => u.Phone).HasMaxLength(30);
        builder.Property(u => u.Status).HasConversion<int>().IsRequired();

        // Account-lockout (docs/specifications/usecases/core/AccountLockout.md) - deliberately separate
        // columns from Status; auto-lockout never touches Status and vice versa (Business Rule 1).
        builder.Property(u => u.FailedLoginAttempts).IsRequired().HasDefaultValue(0);
        builder.Property(u => u.LockedUntil);

        builder.OwnsOne(u => u.Email, email =>
        {
            email.Property(e => e.Value).HasColumnName("Email").HasMaxLength(320).IsRequired();
            email.HasIndex(e => e.Value).IsUnique().HasDatabaseName("UX_User_Email");
        });

        builder.Property(u => u.CreatedAt).IsRequired();
        builder.Property(u => u.CreatedBy).IsRequired();
        // See TenantConfiguration for why this is nullable at the DB level.
        builder.Property(u => u.RowVersion).IsRowVersion().IsRequired(false);

        builder.HasIndex(u => new { u.TenantId, u.UserName }).IsUnique().HasDatabaseName("UX_User_Tenant_UserName");
        builder.HasIndex(u => u.TenantId).HasDatabaseName("IX_User_TenantId");
        builder.HasIndex(u => u.Status).HasDatabaseName("IX_User_Status");

        builder.HasQueryFilter(u => u.DeletedAt == null);

        builder.OwnsMany(u => u.Companies, company =>
        {
            company.ToTable("UserCompany");
            company.WithOwner().HasForeignKey("UserId");
            company.HasKey(c => c.Id);
            // Id is always assigned client-side (Guid.NewGuid() in the UserCompany constructor), never by
            // the database - same latent tracking bug as UserSession (see its own comment below): without
            // this, a UserCompany added to an already-tracked User is marked Modified instead of Added.
            company.Property(c => c.Id).ValueGeneratedNever();
            company.Property(c => c.CompanyId).IsRequired();
            company.Property(c => c.IsDefault).IsRequired();
            company.HasIndex("UserId", nameof(UserCompany.CompanyId)).IsUnique().HasDatabaseName("UX_UserCompany_User_Company");
        });
        builder.Navigation(u => u.Companies).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(u => u.Roles, role =>
        {
            role.ToTable("UserRole");
            role.WithOwner().HasForeignKey("UserId");
            role.HasKey(r => r.Id);
            // Id is always assigned client-side (Guid.NewGuid() in the UserRole constructor), never by the
            // database - same latent tracking bug as UserSession/UserCompany (see their own comments).
            role.Property(r => r.Id).ValueGeneratedNever();
            role.Property(r => r.RoleId).IsRequired();
            role.Property(r => r.AssignedAt).IsRequired();
            role.Property(r => r.AssignedBy).IsRequired();
            role.HasIndex("UserId", nameof(UserRole.RoleId)).IsUnique().HasDatabaseName("UX_UserRole_User_Role");
        });
        builder.Navigation(u => u.Roles).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(u => u.Sessions, session =>
        {
            session.ToTable("UserSession");
            session.WithOwner().HasForeignKey("UserId");
            session.HasKey(s => s.Id);
            // Id is always assigned client-side (Guid.NewGuid() in the UserSession constructor), never
            // by the database. Without this, EF's default Guid-key convention (ValueGeneratedOnAdd)
            // infers a non-default Id means "already exists", so a session added to an *already-tracked*
            // User (e.g. IssueSession during login) gets marked Modified instead of Added and the
            // resulting UPDATE against a nonexistent row throws DbUpdateConcurrencyException.
            session.Property(s => s.Id).ValueGeneratedNever();
            session.Property(s => s.RefreshTokenHash).HasMaxLength(500).IsRequired();
            session.Property(s => s.ExpiresAt).IsRequired();
            session.HasIndex(s => s.RefreshTokenHash).HasDatabaseName("IX_UserSession_RefreshTokenHash");
        });
        builder.Navigation(u => u.Sessions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
