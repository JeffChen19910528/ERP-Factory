using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Depreciation.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.Modules.Finance.Application.Vouchers.Commands.ReverseVoucher;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Depreciation.Commands.ReverseDepreciationPeriod;

/// <summary>Creates a real accounting reversal through the pre-existing ReverseVoucherCommand (General
/// Ledger's own reversal mechanism, unchanged), then marks the Period Reversed - never a silent status flip
/// with no accounting consequence (docs/specifications/usecases/finance/DepreciationManagement.md, Lifecycle
/// - "Reverse", Acceptance Criterion 5).</summary>
public sealed record ReverseDepreciationPeriodCommand(Guid DepreciationScheduleId, Guid DepreciationSchedulePeriodId, DateOnly ReversalPostingDate)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "DepreciationSchedulePeriod";
    public string Action => "Reverse";
    public string? EntityId => DepreciationSchedulePeriodId.ToString();
}

public sealed class ReverseDepreciationPeriodCommandValidator : AbstractValidator<ReverseDepreciationPeriodCommand>
{
    public ReverseDepreciationPeriodCommandValidator()
    {
        RuleFor(x => x.DepreciationScheduleId).NotEmpty();
        RuleFor(x => x.DepreciationSchedulePeriodId).NotEmpty();
    }
}

public sealed class ReverseDepreciationPeriodCommandHandler(
    IDepreciationScheduleRepository scheduleRepository, IFiscalYearRepository fiscalYearRepository, ISender sender, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ReverseDepreciationPeriodCommand>
{
    public async Task Handle(ReverseDepreciationPeriodCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var schedule = await scheduleRepository.GetByIdAsync(request.DepreciationScheduleId, cancellationToken)
            ?? throw new EntityNotFoundException("DepreciationSchedule", request.DepreciationScheduleId);
        schedule.EnsureBelongsToCompany(companyId);

        var period = schedule.Periods.FirstOrDefault(p => p.Id == request.DepreciationSchedulePeriodId)
            ?? throw new EntityNotFoundException("DepreciationSchedulePeriod", request.DepreciationSchedulePeriodId);

        if (period.VoucherId is null)
        {
            throw new BusinessRuleViolationException(
                "DEPRECIATION_PERIOD_POSTED_IMMUTABLE", "This Depreciation Schedule Period has no posted Voucher to reverse.");
        }

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, period.FiscalPeriodId, cancellationToken);

        await sender.Send(new ReverseVoucherCommand(period.VoucherId.Value, request.ReversalPostingDate), cancellationToken);

        schedule.MarkPeriodReversed(period.Id, currentUser.UserId);

        scheduleRepository.Update(schedule);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
