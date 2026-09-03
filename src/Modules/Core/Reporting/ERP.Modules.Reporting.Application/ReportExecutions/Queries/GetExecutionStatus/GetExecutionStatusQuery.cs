using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Reporting.Application.ReportExecutions.Dtos;
using ERP.Modules.Reporting.Application.ReportExecutions.Mapping;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportExecutions.Queries.GetExecutionStatus;

public sealed record GetExecutionStatusQuery(Guid ReportExecutionId) : IQuery<ReportExecutionDto>;

public sealed class GetExecutionStatusQueryHandler(IReportExecutionRepository executionRepository)
    : IRequestHandler<GetExecutionStatusQuery, ReportExecutionDto>
{
    public async Task<ReportExecutionDto> Handle(GetExecutionStatusQuery request, CancellationToken cancellationToken)
    {
        var execution = await executionRepository.GetByIdAsync(request.ReportExecutionId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportExecution", request.ReportExecutionId);

        return execution.ToDto();
    }
}
