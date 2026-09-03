using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.ExchangeDifference.Dtos;
using ERP.Modules.Finance.Application.ExchangeDifference.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentValidation;
using MediatR;
using ExchangeDifferenceOutcome = global::ERP.Modules.Finance.Domain.ExchangeDifference.ExchangeDifferenceOutcome;
using ExchangeDifferenceType = global::ERP.Modules.Finance.Domain.ExchangeDifference.ExchangeDifferenceType;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IRevaluationRunRepository = global::ERP.Modules.Finance.Domain.ExchangeDifference.IRevaluationRunRepository;
using RevaluationResultInput = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationResultInput;
using RevaluationResultOutcome = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationResultOutcome;
using RevaluationRunAggregate = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationRun;
using RevaluationScopeType = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationScopeType;
using SettlementSourceType = global::ERP.Modules.Finance.Domain.ExchangeDifference.SettlementSourceType;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Commands.CreateRevaluationRun;

/// <summary>Persists a Draft Run + its Results from a freshly-computed Preview (docs/specifications/usecases/
/// finance/ExchangeDifferenceManagement.md, Lifecycle - "Create a Run"). Re-runs the identical
/// RevaluationPreviewService the read-only Preview query uses, immediately before persisting, so the snapshot
/// is as fresh as possible; validates the Exchange Gain/Loss Accounts here so a misconfiguration fails fast,
/// before an approver's time is spent (Business Rule 9).</summary>
public sealed record CreateRevaluationRunCommand(
    ExchangeDifferenceType DifferenceType,
    Guid FiscalPeriodId,
    DateOnly RevaluationDate,
    RevaluationScopeType ScopeType,
    Guid? ScopeCurrencyId,
    IReadOnlyList<Guid> ScopeAccountIds,
    IReadOnlyList<RevaluationSettlementRequest> Settlements,
    Guid ExchangeGainAccountId,
    Guid ExchangeLossAccountId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "RevaluationRun";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateRevaluationRunCommandValidator : AbstractValidator<CreateRevaluationRunCommand>
{
    public CreateRevaluationRunCommandValidator()
    {
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.ExchangeGainAccountId).NotEmpty();
        RuleFor(x => x.ExchangeLossAccountId).NotEmpty();
        RuleFor(x => x.ScopeCurrencyId).NotEmpty().When(x => x.ScopeType == RevaluationScopeType.Currency);
        RuleFor(x => x.ScopeAccountIds).NotEmpty().When(x => x.ScopeType == RevaluationScopeType.ExplicitAccounts);
        RuleFor(x => x.Settlements).NotEmpty().When(x => x.ScopeType == RevaluationScopeType.ExplicitSettlements);
    }
}

public sealed class CreateRevaluationRunCommandHandler(
    IRevaluationRunRepository runRepository, RevaluationPreviewService previewService, IFiscalYearRepository fiscalYearRepository,
    IAccountRepository accountRepository, IRevaluationRunNumberGenerator runNumberGenerator, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateRevaluationRunCommand, Guid>
{
    public async Task<Guid> Handle(CreateRevaluationRunCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Revaluation Run.");

        RevaluationRunAggregate.EnsureScopeMatchesDifferenceType(request.DifferenceType, request.ScopeType);

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        // Business Rule 9: fail fast before an approver's time is spent - re-checked again at Post time in the
        // Workflow outcome handler because an Account can be deactivated between Create and Post.
        await ExchangeDifferenceAccountValidation.ValidateExchangeAccountAsync(
            accountRepository, companyId, request.ExchangeGainAccountId, cancellationToken);
        await ExchangeDifferenceAccountValidation.ValidateExchangeAccountAsync(
            accountRepository, companyId, request.ExchangeLossAccountId, cancellationToken);

        var preview = await previewService.PreviewAsync(
            companyId, request.DifferenceType, request.FiscalPeriodId, request.RevaluationDate, request.ScopeType, request.ScopeCurrencyId,
            request.ScopeAccountIds, request.Settlements, cancellationToken);

        var resultInputs = preview.Lines
            .Select(l => new RevaluationResultInput(
                l.AccountId,
                l.CurrencyId,
                l.FiscalPeriodId,
                Enum.Parse<global::ERP.Modules.Finance.Domain.Accounts.AccountGroup>(l.AccountGroup),
                l.ForeignCurrencyAmount,
                l.PreviousRate,
                l.RevaluationRate,
                l.CarryingFunctionalAmount,
                l.RevaluedFunctionalAmount,
                l.ExchangeDifferenceAmount,
                Enum.Parse<ExchangeDifferenceOutcome>(l.DifferenceOutcome),
                Enum.Parse<RevaluationResultOutcome>(l.Outcome),
                l.SkipReason,
                l.FailureReason,
                l.SettlementSourceType is null ? null : Enum.Parse<SettlementSourceType>(l.SettlementSourceType),
                l.SettlementReferenceId))
            .ToList();

        var runNumber = await runNumberGenerator.NextAsync(companyId, cancellationToken);

        var run = RevaluationRunAggregate.Create(
            currentUser.TenantId, companyId, runNumber, request.DifferenceType, request.FiscalPeriodId, request.RevaluationDate,
            request.ScopeType, request.ScopeCurrencyId, request.ScopeAccountIds, request.ExchangeGainAccountId, request.ExchangeLossAccountId,
            resultInputs, currentUser.UserId);

        runRepository.Add(run);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return run.Id;
    }
}
