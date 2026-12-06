using ERP.Modules.Organization.Application.Departments.Dtos;
using ERP.Modules.Organization.Application.Departments.Queries.GetDepartmentsByCompany;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Organization.Infrastructure.Persistence.ReadStores;

public sealed class DepartmentReadStore(OrganizationDbContext dbContext) : IDepartmentReadStore
{
    public async Task<IReadOnlyCollection<DepartmentDto>> GetByCompanyAsync(Guid companyId, CancellationToken cancellationToken = default) =>
        await dbContext.Departments.AsNoTracking()
            .Where(d => d.CompanyId == companyId)
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto(d.Id, d.CompanyId, d.Code, d.Name, d.ParentDepartmentId, d.ManagerId, d.Status.ToString()))
            .ToListAsync(cancellationToken);
}
