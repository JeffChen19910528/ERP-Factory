namespace ERP.Modules.Reporting.Domain.ReportDefinitions;

public interface IReportDefinitionRepository
{
    Task<ReportDefinition?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> CodeExistsAsync(Guid tenantId, string code, CancellationToken cancellationToken = default);

    void Add(ReportDefinition aggregate);

    void Update(ReportDefinition aggregate);

    void Remove(ReportDefinition aggregate);
}
