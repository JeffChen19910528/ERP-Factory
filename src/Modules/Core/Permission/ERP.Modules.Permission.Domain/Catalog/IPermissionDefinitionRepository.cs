using ERP.SharedKernel.Domain;

namespace ERP.Modules.Permission.Domain.Catalog;

public interface IPermissionDefinitionRepository : IRepository<PermissionDefinition, Guid>
{
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
}
