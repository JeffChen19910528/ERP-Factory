using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Depreciation.Dtos;
using ERP.Modules.Finance.Application.Depreciation.Services;
using ERP.SharedKernel.Context;
using MediatR;
using DepreciationRunScopeType = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationRunScopeType;

namespace ERP.Modules.Finance.Application.Depreciation.Queries.PreviewDepreciationRun;

/// <summary>Implemented as a Query, not a Command - it computes eligibility/amounts without persisting
/// anything (zero side effects), matching this codebase's own CQRS convention that Queries never modify state
/// (docs/specifications/usecases/finance/DepreciationManagement.md, Lifecycle - "Preview a Run").</summary>
public sealed record PreviewDepreciationRunQuery(
    Guid FiscalPeriodId, DateOnly RunDate, DepreciationRunScopeType ScopeType, Guid? ScopeAssetCategoryId, IReadOnlyList<Guid> ScopeAssetIds,
    IReadOnlyDictionary<Guid, decimal>? ActualUnitsProducedByAssetId) : IQuery<DepreciationRunPreviewDto>;

public sealed class PreviewDepreciationRunQueryHandler(DepreciationRunPreviewService previewService, ICurrentUserContext currentUser)
    : IRequestHandler<PreviewDepreciationRunQuery, DepreciationRunPreviewDto>
{
    public async Task<DepreciationRunPreviewDto> Handle(PreviewDepreciationRunQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        return await previewService.PreviewAsync(
            companyId, request.FiscalPeriodId, request.RunDate, request.ScopeType, request.ScopeAssetCategoryId, request.ScopeAssetIds,
            request.ActualUnitsProducedByAssetId, cancellationToken);
    }
}
