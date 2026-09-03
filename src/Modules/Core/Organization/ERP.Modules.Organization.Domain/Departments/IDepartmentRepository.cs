using ERP.SharedKernel.Domain;

namespace ERP.Modules.Organization.Domain.Departments;

public interface IDepartmentRepository : IRepository<Department, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);
}
