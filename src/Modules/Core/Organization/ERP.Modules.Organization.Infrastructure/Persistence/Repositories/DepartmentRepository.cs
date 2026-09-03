using ERP.Modules.Organization.Domain.Departments;
using Microsoft.EntityFrameworkCore;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Organization.Infrastructure.Persistence.Repositories;

public sealed class DepartmentRepository(OrganizationDbContext dbContext) : EfRepository<Department, Guid>(dbContext), IDepartmentRepository
{
    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.Departments.AnyAsync(d => d.CompanyId == companyId && d.Code == code, cancellationToken);

}
