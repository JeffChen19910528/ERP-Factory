using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Reporting.Application.ReportExecutions.Jobs;
using ERP.Modules.Reporting.Application.ReportSchedules.Services;
using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.Modules.Reporting.Domain.ReportSchedules;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using Hangfire;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportSchedules.Commands.UpdateReportSchedule;

public sealed record UpdateReportScheduleCommand(
    Guid ReportScheduleId,
    string Name,
    string CronExpression,
    IReadOnlyDictionary<string, string> Parameters,
    ReportOutputFormat OutputFormat,
    string RecipientEmail) : ICommand, IAuditableCommand
{
    public string ModuleName => "Reporting";
    public string EntityName => "ReportSchedule";
    public string Action => "Update";
    public string? EntityId => ReportScheduleId.ToString();
}

public sealed class UpdateReportScheduleCommandValidator : AbstractValidator<UpdateReportScheduleCommand>
{
    public UpdateReportScheduleCommandValidator()
    {
        RuleFor(x => x.ReportScheduleId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.CronExpression).NotEmpty().MaximumLength(100);
        RuleFor(x => x.RecipientEmail).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(x => x.OutputFormat).IsInEnum();
    }
}

public sealed class UpdateReportScheduleCommandHandler(
    IReportScheduleRepository scheduleRepository,
    IRecurringJobManager recurringJobManager,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateReportScheduleCommand>
{
    public async Task Handle(UpdateReportScheduleCommand request, CancellationToken cancellationToken)
    {
        var schedule = await scheduleRepository.GetByIdAsync(request.ReportScheduleId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportSchedule", request.ReportScheduleId);

        schedule.Update(request.Name, request.CronExpression, request.Parameters, request.OutputFormat, request.RecipientEmail, currentUser.UserId);

        scheduleRepository.Update(schedule);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (schedule.Status == Domain.ReportSchedules.ReportScheduleStatus.Active)
        {
            recurringJobManager.AddOrUpdate<IReportScheduleRunner>(
                ReportScheduleJobKeys.RecurringJobId(schedule.Id),
                runner => runner.RunAsync(schedule.Id, CancellationToken.None),
                schedule.CronExpression);
        }
    }
}
