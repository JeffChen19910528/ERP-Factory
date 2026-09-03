using ERP.SharedKernel.Domain;

namespace ERP.Modules.Permission.Domain.Roles;

public interface IRoleRepository : IRepository<Role, Guid>
{
    Task<bool> CodeExistsAsync(Guid tenantId, string code, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Role>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);
}
