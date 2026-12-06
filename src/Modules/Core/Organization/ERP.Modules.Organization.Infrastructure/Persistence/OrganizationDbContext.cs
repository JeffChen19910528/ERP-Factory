using ERP.Modules.Organization.Domain.Companies;
using ERP.Modules.Organization.Domain.Departments;
using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Organization.Infrastructure.Persistence;

public sealed class OrganizationDbContext(DbContextOptions<OrganizationDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<Company> Companies => Set<Company>();

    public DbSet<Department> Departments => Set<Department>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("organization");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrganizationDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
