using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Depreciation.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Depreciation.Commands.CreateDepreciationAdjustment;

/// <summary>Not a parallel posting mechanism - creates one new DepreciationSchedulePeriod row (Status =
/// Scheduled) which then flows through the exact same Run/Post pipeline as an ordinary calculated period
/// (docs/specifications/usecases/finance/DepreciationManagement.md, Domain Model - "Depreciation Adjustment").</summary>
public sealed record CreateDepreciationAdjustmentCommand(Guid DepreciationScheduleId, decimal Amount, string Reason, DateOnly PeriodDate)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "DepreciationSchedule";
    public string Action => "CreateAdjustment";
    public string? EntityId => DepreciationScheduleId.ToString();
}

public sealed class CreateDepreciationAdjustmentCommandValidator : AbstractValidator<CreateDepreciationAdjustmentCommand>
{
    public CreateDepreciationAdjustmentCommandValidator()
    {
        RuleFor(x => x.DepreciationScheduleId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Reason).NotEmpty();
    }
}

public sealed class CreateDepreciationAdjustmentCommandHandler(
    IDepreciationScheduleRepository scheduleRepository, IFiscalYearRepository fiscalYearRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateDepreciationAdjustmentCommand, Guid>
{
    public async Task<Guid> Handle(CreateDepreciationAdjustmentCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var schedule = await scheduleRepository.GetByIdAsync(request.DepreciationScheduleId, cancellationToken)
            ?? throw new EntityNotFoundException("DepreciationSchedule", request.DepreciationScheduleId);
        schedule.EnsureBelongsToCompany(companyId);

        var fiscalYear = await fiscalYearRepository.GetByPeriodDateAsync(companyId, request.PeriodDate, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalPeriod", request.PeriodDate.ToString());
        var fiscalPeriod = fiscalYear.Periods.FirstOrDefault(p => p.StartDate <= request.PeriodDate && p.EndDate >= request.PeriodDate)
            ?? throw new EntityNotFoundException("FiscalPeriod", request.PeriodDate.ToString());

        var periodId = schedule.AddAdjustmentPeriod(fiscalPeriod.Id, request.PeriodDate, request.PeriodDate, request.Amount, request.Reason, currentUser.UserId);

        scheduleRepository.Update(schedule);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return periodId;
    }
}
