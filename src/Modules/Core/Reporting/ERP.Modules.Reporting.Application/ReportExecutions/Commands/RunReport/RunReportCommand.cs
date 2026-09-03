using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Reporting.Application.ReportExecutions.Services;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportExecutions.Commands.RunReport;

/// <summary>
/// Synchronous, interactive run: creates the ReportExecution and runs it to completion in the same
/// request, returning the exported bytes directly. Intended for small/quick reports. Never notifies
/// (IsScheduled is always false here) - the caller already has the bytes. For anything scheduled or that
/// should not block the HTTP request, use RunReportAsyncCommand instead.
/// </summary>
public sealed record RunReportCommand(
    Guid ReportDefinitionId,
    IReadOnlyDictionary<string, string> Parameters,
    ReportOutputFormat OutputFormat) : ICommand<RunReportResult>, IAuditableCommand
{
    public string ModuleName => "Reporting";
    public string EntityName => "ReportExecution";
    public string Action => "Run";
    public string? EntityId => ReportDefinitionId.ToString();
}

public sealed record RunReportResult(Guid ReportExecutionId, byte[] Content, string ContentType, string FileName);

public sealed class RunReportCommandValidator : AbstractValidator<RunReportCommand>
{
    public RunReportCommandValidator()
    {
        RuleFor(x => x.ReportDefinitionId).NotEmpty();
        RuleFor(x => x.OutputFormat).IsInEnum();
    }
}

public sealed class RunReportCommandHandler(
    IReportDefinitionRepository definitionRepository,
    IReportExecutionRepository executionRepository,
    IReportExecutionRunner runner,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RunReportCommand, RunReportResult>
{
    public async Task<RunReportResult> Handle(RunReportCommand request, CancellationToken cancellationToken)
    {
        var definition = await definitionRepository.GetByIdAsync(request.ReportDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportDefinition", request.ReportDefinitionId);

        if (definition.Status != ReportDefinitionStatus.Active)
        {
            throw new BusinessRuleViolationException("REPORT_DEFINITION_NOT_ACTIVE", "Only an Active report definition can be run.");
        }

        var execution = ReportExecution.Request(
            currentUser.TenantId, definition.Id, currentUser.UserId, currentUser.UserName,
            request.Parameters, request.OutputFormat, isScheduled: false, notificationRecipient: null, DateTimeOffset.UtcNow);

        executionRepository.Add(execution);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var bytes = await runner.RunAsync(execution.Id, cancellationToken);

        var contentType = request.OutputFormat switch
        {
            ReportOutputFormat.Csv => "text/csv",
            ReportOutputFormat.Excel => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ReportOutputFormat.Pdf => "application/pdf",
            _ => "application/octet-stream"
        };
        var extension = request.OutputFormat switch
        {
            ReportOutputFormat.Csv => "csv",
            ReportOutputFormat.Excel => "xlsx",
            ReportOutputFormat.Pdf => "pdf",
            _ => "bin"
        };

        return new RunReportResult(execution.Id, bytes, contentType, $"{definition.Code}-{execution.Id:N}.{extension}");
    }
}
