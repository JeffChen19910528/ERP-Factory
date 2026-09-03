using ERP.Modules.Reporting.Application.ReportSchedules.Dtos;
using ERP.Modules.Reporting.Domain.ReportSchedules;

namespace ERP.Modules.Reporting.Application.ReportSchedules.Mapping;

public static class ReportScheduleMapping
{
    public static ReportScheduleDto ToDto(this ReportSchedule schedule) => new(
        schedule.Id,
        schedule.ReportDefinitionId,
        schedule.Name,
        schedule.CronExpression,
        schedule.OutputFormat.ToString(),
        schedule.RecipientEmail,
        schedule.Status.ToString(),
        schedule.Parameters.Select(p => new ReportScheduleParameterDto(p.Name, p.Value)).ToList());
}
