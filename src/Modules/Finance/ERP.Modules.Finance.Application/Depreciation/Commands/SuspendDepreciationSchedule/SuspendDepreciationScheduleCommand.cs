using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Depreciation.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;

namespace ERP.Modules.Finance.Application.Depreciation.Commands.SuspendDepreciationSchedule;

/// <summary>A manual Suspend, distinct from the automatic Suspend DepreciationScheduleSuspensionService applies
/// on Disposal/Retirement - e.g. a Finance Manager pausing an in-service Asset's Depreciation for an
/// operational reason (docs/specifications/usecases/finance/DepreciationManagement.md, Lifecycle).</summary>
public sealed record SuspendDepreciationScheduleCommand(Guid DepreciationScheduleId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "DepreciationSchedule";
    public string Action => "Suspend";
    public string? EntityId => DepreciationScheduleId.ToString();
}

public sealed class SuspendDepreciationScheduleCommandValidator : AbstractValidator<SuspendDepreciationScheduleCommand>
{
    public SuspendDepreciationScheduleCommandValidator() => RuleFor(x => x.DepreciationScheduleId).NotEmpty();
}

public sealed class SuspendDepreciationScheduleCommandHandler(
    IDepreciationScheduleRepository scheduleRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<SuspendDepreciationScheduleCommand>
{
    public async Task Handle(SuspendDepreciationScheduleCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var schedule = await scheduleRepository.GetByIdAsync(request.DepreciationScheduleId, cancellationToken)
            ?? throw new EntityNotFoundException("DepreciationSchedule", request.DepreciationScheduleId);
        schedule.EnsureBelongsToCompany(companyId);

        schedule.Suspend(currentUser.UserId);

        scheduleRepository.Update(schedule);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
