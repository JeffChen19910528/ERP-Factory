using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Reporting.Application.ReportExecutions.Jobs;
using ERP.Modules.Reporting.Domain.ReportSchedules;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using Hangfire;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportSchedules.Commands.DeleteReportSchedule;

public sealed record DeleteReportScheduleCommand(Guid ReportScheduleId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Reporting";
    public string EntityName => "ReportSchedule";
    public string Action => "Delete";
    public string? EntityId => ReportScheduleId.ToString();
}

public sealed class DeleteReportScheduleCommandValidator : AbstractValidator<DeleteReportScheduleCommand>
{
    public DeleteReportScheduleCommandValidator() => RuleFor(x => x.ReportScheduleId).NotEmpty();
}

public sealed class DeleteReportScheduleCommandHandler(
    IReportScheduleRepository scheduleRepository,
    IRecurringJobManager recurringJobManager,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeleteReportScheduleCommand>
{
    public async Task Handle(DeleteReportScheduleCommand request, CancellationToken cancellationToken)
    {
        var schedule = await scheduleRepository.GetByIdAsync(request.ReportScheduleId, cancellationToken)
            ?? throw new EntityNotFoundException("ReportSchedule", request.ReportScheduleId);

        schedule.Delete(currentUser.UserId);
        scheduleRepository.Update(schedule);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        recurringJobManager.RemoveIfExists(ReportScheduleJobKeys.RecurringJobId(schedule.Id));
    }
}
