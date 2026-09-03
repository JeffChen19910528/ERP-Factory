namespace ERP.Modules.Dashboard.Domain.DashboardDefinitions;

public interface IDashboardDefinitionRepository
{
    Task<DashboardDefinition?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> CodeExistsAsync(Guid tenantId, string code, CancellationToken cancellationToken = default);

    void Add(DashboardDefinition aggregate);

    void Update(DashboardDefinition aggregate);

    void Remove(DashboardDefinition aggregate);
}
