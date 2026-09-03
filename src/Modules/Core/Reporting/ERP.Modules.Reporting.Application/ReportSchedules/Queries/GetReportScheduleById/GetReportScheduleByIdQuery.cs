using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Reporting.Application.ReportSchedules.Dtos;
using ERP.Modules.Reporting.Application.ReportSchedules.Mapping;
using ERP.Modules.Reporting.Domain.ReportSchedules;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportSchedules.Queries.GetReportScheduleById;

public sealed record GetReportScheduleByIdQuery(Guid ReportScheduleId) : IQuery<ReportScheduleDto>;

public sealed class GetReportScheduleByIdQueryHandler(IReportScheduleRepository scheduleRepository)
    : IRequestHandler<GetReportScheduleByIdQuery, ReportScheduleDto>
{
    public async Task<ReportScheduleDto> Handle(GetReportScheduleByIdQuery request, CancellationToken cancellationToken)
    {
        var schedule = await scheduleRepository.GetByIdAsync(request.ReportScheduleId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportSchedule", request.ReportScheduleId);

        return schedule.ToDto();
    }
}
