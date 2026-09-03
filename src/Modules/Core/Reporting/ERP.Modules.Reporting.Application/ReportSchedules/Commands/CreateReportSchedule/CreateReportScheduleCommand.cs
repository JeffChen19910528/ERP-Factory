using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Reporting.Application.ReportExecutions.Jobs;
using ERP.Modules.Reporting.Application.ReportSchedules.Services;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.Modules.Reporting.Domain.ReportSchedules;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using Hangfire;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportSchedules.Commands.CreateReportSchedule;

public sealed record CreateReportScheduleCommand(
    Guid ReportDefinitionId,
    string Name,
    string CronExpression,
    IReadOnlyDictionary<string, string> Parameters,
    ReportOutputFormat OutputFormat,
    string RecipientEmail) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Reporting";
    public string EntityName => "ReportSchedule";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateReportScheduleCommandValidator : AbstractValidator<CreateReportScheduleCommand>
{
    public CreateReportScheduleCommandValidator()
    {
        RuleFor(x => x.ReportDefinitionId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.CronExpression).NotEmpty().MaximumLength(100);
        RuleFor(x => x.RecipientEmail).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(x => x.OutputFormat).IsInEnum();
    }
}

/// <summary>
/// Registers the schedule as a Hangfire recurring job (reusing the scheduler already wired into
/// ERP.WebHost/Program.cs) keyed deterministically by the new aggregate's Id, invoking
/// IReportScheduleRunner.RunAsync when it fires.
/// </summary>
public sealed class CreateReportScheduleCommandHandler(
    IReportDefinitionRepository definitionRepository,
    IReportScheduleRepository scheduleRepository,
    IRecurringJobManager recurringJobManager,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateReportScheduleCommand, Guid>
{
    public async Task<Guid> Handle(CreateReportScheduleCommand request, CancellationToken cancellationToken)
    {
        var definition = await definitionRepository.GetByIdAsync(request.ReportDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportDefinition", request.ReportDefinitionId);

        if (definition.Status != ReportDefinitionStatus.Active)
        {
            throw new BusinessRuleViolationException("REPORT_DEFINITION_NOT_ACTIVE", "Only an Active report definition can be scheduled.");
        }

        var schedule = ReportSchedule.Create(
            currentUser.TenantId, definition.Id, request.Name, request.CronExpression, request.Parameters,
            request.OutputFormat, request.RecipientEmail, currentUser.UserId);

        scheduleRepository.Add(schedule);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        recurringJobManager.AddOrUpdate<IReportScheduleRunner>(
            ReportScheduleJobKeys.RecurringJobId(schedule.Id),
            runner => runner.RunAsync(schedule.Id, CancellationToken.None),
            schedule.CronExpression);

        return schedule.Id;
    }
}
