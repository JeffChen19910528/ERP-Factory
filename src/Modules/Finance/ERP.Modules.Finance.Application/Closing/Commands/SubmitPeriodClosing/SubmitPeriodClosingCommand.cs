using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Closing.Services;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ClosingType = global::ERP.Modules.Finance.Domain.Closing.ClosingType;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IPeriodClosingRepository;

namespace ERP.Modules.Finance.Application.Closing.Commands.SubmitPeriodClosing;

/// <summary>One (ChecklistItemId, OverrideJustification) pair - applied to the Draft snapshot before Submit
/// validates it (Business Rule 4, docs/specifications/usecases/finance/FinancialClosing.md).</summary>
public sealed record ChecklistOverrideInput(Guid ChecklistItemId, string OverrideJustification);

/// <summary>Draft -> PendingApproval, starts a Workflow approval instance. Re-validates
/// PERIOD_CLOSING_ALREADY_PENDING (Business Rule 2/9) immediately before the Domain Submit call - the same
/// "application-layer pre-check plus the aggregate's own RowVersion as the last line of defense" two-layer
/// idempotency shape Depreciation's own sprint established (now additionally backstopped by a real database
/// unique index, per the security review fix).
///
/// <paramref name="ExpectedClosingType"/> (security review fix, 2026-08-28): the API exposes two distinct
/// endpoints/permissions for Close vs. Reopen (Reopen is the more sensitive action, mirroring
/// FiscalPeriod.Reopen's own already-established "deliberately separate, more sensitive permission than
/// Close/Lock" precedent) - this field lets the Handler assert the loaded row's own ClosingType actually
/// matches the endpoint the caller used, so a caller holding only the weaker Close permission can never
/// Submit a Reopen attempt by calling the Close endpoint against a PeriodReopen row's id
/// (CLOSING_TYPE_ENDPOINT_MISMATCH). The Workflow DocumentType is likewise varied by ClosingType (TargetModule
/// stays constant, since that is PeriodClosingWorkflowOutcomeHandler's own routing key, not a
/// Workflow-approval-chain selector) so Workflow can be configured with a stricter approval chain for Reopen
/// independently of Close.</summary>
public sealed record SubmitPeriodClosingCommand(
    Guid PeriodClosingId, IReadOnlyList<ChecklistOverrideInput>? Overrides, ClosingType ExpectedClosingType) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "PeriodClosing";
    public string Action => "Submit";
    public string? EntityId => PeriodClosingId.ToString();
}

public sealed class SubmitPeriodClosingCommandValidator : AbstractValidator<SubmitPeriodClosingCommand>
{
    public SubmitPeriodClosingCommandValidator() => RuleFor(x => x.PeriodClosingId).NotEmpty();
}

public sealed class SubmitPeriodClosingCommandHandler(
    IPeriodClosingRepository periodClosingRepository, IFiscalYearRepository fiscalYearRepository, IWorkflowService workflowService,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<SubmitPeriodClosingCommand>
{
    private const string TargetModule = "Finance.PeriodClosing";

    public async Task Handle(SubmitPeriodClosingCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var periodClosing = await periodClosingRepository.GetByIdAsync(request.PeriodClosingId, cancellationToken)
            ?? throw new EntityNotFoundException("PeriodClosing", request.PeriodClosingId);

        periodClosing.EnsureBelongsToCompany(companyId);

        if (periodClosing.ClosingType != request.ExpectedClosingType)
        {
            throw new BusinessRuleViolationException(
                "CLOSING_TYPE_ENDPOINT_MISMATCH",
                $"This Period Closing is a {periodClosing.ClosingType} attempt and cannot be Submitted through the {request.ExpectedClosingType} endpoint.");
        }

        foreach (var overrideInput in request.Overrides ?? [])
        {
            periodClosing.ApplyChecklistOverride(overrideInput.ChecklistItemId, overrideInput.OverrideJustification, currentUser.UserId);
        }

        if (await periodClosingRepository.HasPendingAttemptAsync(companyId, periodClosing.FiscalPeriodId, cancellationToken))
        {
            throw new BusinessRuleViolationException(
                "PERIOD_CLOSING_ALREADY_PENDING", "Another PendingApproval Closing/Reopen attempt already exists for this Fiscal Period.");
        }

        var fiscalYear = await fiscalYearRepository.GetByFiscalPeriodIdAsync(companyId, periodClosing.FiscalPeriodId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalPeriod", periodClosing.FiscalPeriodId);

        var period = fiscalYear.Periods.First(p => p.Id == periodClosing.FiscalPeriodId);

        periodClosing.Submit(period.Status, currentUser.UserId);

        var documentType = periodClosing.ClosingType == ClosingType.PeriodReopen ? "Finance.PeriodClosing.Reopen" : "Finance.PeriodClosing.Close";
        var workflowInstanceId = await workflowService.StartApprovalAsync(
            documentType, TargetModule, periodClosing.Id.ToString(), cancellationToken);
        periodClosing.AttachWorkflowInstance(workflowInstanceId, currentUser.UserId);

        periodClosingRepository.Update(periodClosing);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
