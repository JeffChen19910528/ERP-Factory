namespace ERP.Modules.Reporting.Domain.ReportSchedules;

public interface IReportScheduleRepository
{
    Task<ReportSchedule?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    void Add(ReportSchedule aggregate);

    void Update(ReportSchedule aggregate);

    void Remove(ReportSchedule aggregate);
}
