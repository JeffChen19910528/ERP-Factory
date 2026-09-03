using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Reporting.Application.ReportExecutions.Jobs;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using Hangfire;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportExecutions.Commands.RunReportAsync;

/// <summary>
/// Creates a Pending ReportExecution and enqueues a Hangfire job (reusing the existing scheduler wired
/// into ERP.WebHost/Program.cs) to run it in the background, then returns immediately with the execution
/// id for polling via GetExecutionStatusQuery. Because this run is not interactive, it notifies the
/// requester (NotificationRecipient = the requester's own user name) when the job finishes or fails.
/// </summary>
public sealed record RunReportAsyncCommand(
    Guid ReportDefinitionId,
    IReadOnlyDictionary<string, string> Parameters,
    ReportOutputFormat OutputFormat) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Reporting";
    public string EntityName => "ReportExecution";
    public string Action => "RunAsync";
    public string? EntityId => ReportDefinitionId.ToString();
}

public sealed class RunReportAsyncCommandValidator : AbstractValidator<RunReportAsyncCommand>
{
    public RunReportAsyncCommandValidator()
    {
        RuleFor(x => x.ReportDefinitionId).NotEmpty();
        RuleFor(x => x.OutputFormat).IsInEnum();
    }
}

public sealed class RunReportAsyncCommandHandler(
    IReportDefinitionRepository definitionRepository,
    IReportExecutionRepository executionRepository,
    IBackgroundJobClient backgroundJobClient,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<RunReportAsyncCommand, Guid>
{
    public async Task<Guid> Handle(RunReportAsyncCommand request, CancellationToken cancellationToken)
    {
        var definition = await definitionRepository.GetByIdAsync(request.ReportDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportDefinition", request.ReportDefinitionId);

        if (definition.Status != ReportDefinitionStatus.Active)
        {
            throw new BusinessRuleViolationException("REPORT_DEFINITION_NOT_ACTIVE", "Only an Active report definition can be run.");
        }

        var execution = ReportExecution.Request(
            currentUser.TenantId, definition.Id, currentUser.UserId, currentUser.UserName,
            request.Parameters, request.OutputFormat, isScheduled: true, notificationRecipient: currentUser.UserName, DateTimeOffset.UtcNow);

        executionRepository.Add(execution);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        backgroundJobClient.Enqueue<IReportExecutionJob>(job => job.RunAsync(execution.Id, CancellationToken.None));

        return execution.Id;
    }
}
