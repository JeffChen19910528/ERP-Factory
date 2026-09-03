using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Closing.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ClosingType = global::ERP.Modules.Finance.Domain.Closing.ClosingType;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IPeriodClosingRepository;
using PeriodClosingAggregate = global::ERP.Modules.Finance.Domain.Closing.PeriodClosing;

namespace ERP.Modules.Finance.Application.Closing.Commands.CreatePeriodClosing;

/// <summary>Runs ClosingReadinessService and persists the resulting Checklist as a Draft PeriodClosing
/// (docs/specifications/usecases/finance/FinancialClosing.md, Lifecycle - Draft). Never itself creates a
/// Journal Entry/Voucher/touches LedgerBalance - Financial Closing only ever orchestrates the existing
/// FiscalYear transitions, and only once Approved.</summary>
public sealed record CreatePeriodClosingCommand(Guid FiscalPeriodId, ClosingType ClosingType, string Reason) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "PeriodClosing";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreatePeriodClosingCommandValidator : AbstractValidator<CreatePeriodClosingCommand>
{
    public CreatePeriodClosingCommandValidator()
    {
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.ClosingType).Must(t => t is ClosingType.PeriodClose or ClosingType.PeriodReopen)
            .WithMessage("A Period Closing's own Closing Type must be PeriodClose or PeriodReopen.");
        RuleFor(x => x.Reason).NotEmpty();
    }
}

public sealed class CreatePeriodClosingCommandHandler(
    IPeriodClosingRepository periodClosingRepository, IFiscalYearRepository fiscalYearRepository, ClosingReadinessService readinessService,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CreatePeriodClosingCommand, Guid>
{
    public async Task<Guid> Handle(CreatePeriodClosingCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Period Closing.");

        var fiscalYear = await fiscalYearRepository.GetByFiscalPeriodIdAsync(companyId, request.FiscalPeriodId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalPeriod", request.FiscalPeriodId);

        var period = fiscalYear.Periods.First(p => p.Id == request.FiscalPeriodId);

        var checklistResults = await readinessService.RunPeriodChecklistAsync(companyId, request.FiscalPeriodId, period.EndDate, cancellationToken);

        var periodClosing = PeriodClosingAggregate.Create(
            currentUser.TenantId, companyId, request.FiscalPeriodId, fiscalYear.Id, request.ClosingType, request.Reason,
            checklistResults.Select(i => (i.ItemType, i.Result, i.Detail)).ToList(), currentUser.UserId);

        periodClosingRepository.Add(periodClosing);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return periodClosing.Id;
    }
}
