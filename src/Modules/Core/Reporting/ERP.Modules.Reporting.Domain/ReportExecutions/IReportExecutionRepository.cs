namespace ERP.Modules.Reporting.Domain.ReportExecutions;

public interface IReportExecutionRepository
{
    Task<ReportExecution?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(ReportExecution aggregate);

    void Update(ReportExecution aggregate);
}
