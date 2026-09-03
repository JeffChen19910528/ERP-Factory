using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Reporting.Application.Export;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportExecutions.Queries.GetExecutionResult;

public sealed record GetExecutionResultQuery(Guid ReportExecutionId) : IQuery<ReportResultFile>;

public sealed class GetExecutionResultQueryHandler(IReportExecutionRepository executionRepository, IReportResultStorage resultStorage)
    : IRequestHandler<GetExecutionResultQuery, ReportResultFile>
{
    public async Task<ReportResultFile> Handle(GetExecutionResultQuery request, CancellationToken cancellationToken)
    {
        var execution = await executionRepository.GetByIdAsync(request.ReportExecutionId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportExecution", request.ReportExecutionId);

        if (execution.Status != ReportExecutionStatus.Completed || string.IsNullOrWhiteSpace(execution.ResultFileReference))
        {
            throw new EntityNotFoundException("ReportExecutionResult", request.ReportExecutionId);
        }

        return await resultStorage.ReadAsync(execution.ResultFileReference, cancellationToken);
    }
}
