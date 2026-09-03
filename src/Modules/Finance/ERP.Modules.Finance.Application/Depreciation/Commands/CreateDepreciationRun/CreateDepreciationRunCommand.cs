using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.Depreciation.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentValidation;
using MediatR;
using DepreciationRunAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRun;
using DepreciationRunLineInput = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRunLineInput;
using DepreciationRunLineOutcome = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRunLineOutcome;
using DepreciationRunScopeType = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRunScopeType;
using IDepreciationRunRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.Depreciation.Commands.CreateDepreciationRun;

/// <summary>Persists a Draft Run + its Lines from a freshly-computed Preview (docs/specifications/usecases/
/// finance/DepreciationManagement.md, Lifecycle - "Preview a Run" / "Post"). Re-runs the same
/// DepreciationRunPreviewService the read-only Preview query uses, immediately before persisting, so the
/// snapshot is as fresh as possible.</summary>
public sealed record CreateDepreciationRunCommand(
    Guid FiscalPeriodId, DateOnly RunDate, DepreciationRunScopeType ScopeType, Guid? ScopeAssetCategoryId, IReadOnlyList<Guid> ScopeAssetIds,
    IReadOnlyDictionary<Guid, decimal>? ActualUnitsProducedByAssetId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "DepreciationRun";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateDepreciationRunCommandValidator : AbstractValidator<CreateDepreciationRunCommand>
{
    public CreateDepreciationRunCommandValidator()
    {
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.ScopeAssetCategoryId).NotEmpty().When(x => x.ScopeType == DepreciationRunScopeType.AssetCategory);
        RuleFor(x => x.ScopeAssetIds).NotEmpty().When(x => x.ScopeType == DepreciationRunScopeType.ExplicitAssets);
    }
}

public sealed class CreateDepreciationRunCommandHandler(
    IDepreciationRunRepository runRepository, DepreciationRunPreviewService previewService, IFiscalYearRepository fiscalYearRepository,
    IDepreciationRunNumberGenerator runNumberGenerator, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreateDepreciationRunCommand, Guid>
{
    public async Task<Guid> Handle(CreateDepreciationRunCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Depreciation Run.");

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        var preview = await previewService.PreviewAsync(
            companyId, request.FiscalPeriodId, request.RunDate, request.ScopeType, request.ScopeAssetCategoryId, request.ScopeAssetIds,
            request.ActualUnitsProducedByAssetId, cancellationToken);

        var runNumber = await runNumberGenerator.NextAsync(companyId, cancellationToken);

        var lineInputs = preview.Lines
            .Select(l => new DepreciationRunLineInput(
                l.FixedAssetId, l.DepreciationScheduleId, l.DepreciationSchedulePeriodId, l.DepreciationAmount,
                Enum.Parse<DepreciationRunLineOutcome>(l.Outcome), l.SkipReason, l.FailureReason))
            .ToList();

        var run = DepreciationRunAggregate.Create(
            currentUser.TenantId, companyId, runNumber, request.FiscalPeriodId, request.RunDate, request.ScopeType, request.ScopeAssetCategoryId,
            request.ScopeAssetIds, lineInputs, currentUser.UserId);

        runRepository.Add(run);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return run.Id;
    }
}
