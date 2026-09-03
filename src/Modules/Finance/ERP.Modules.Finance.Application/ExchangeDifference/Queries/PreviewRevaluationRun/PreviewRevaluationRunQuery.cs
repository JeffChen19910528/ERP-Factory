using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.ExchangeDifference.Dtos;
using ERP.Modules.Finance.Application.ExchangeDifference.Services;
using ERP.SharedKernel.Context;
using MediatR;
using ExchangeDifferenceType = global::ERP.Modules.Finance.Domain.ExchangeDifference.ExchangeDifferenceType;
using RevaluationScopeType = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationScopeType;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Queries.PreviewRevaluationRun;

/// <summary>Implemented as a Query, not a Command - it computes eligibility/amounts without persisting
/// anything, matching this codebase's own CQRS convention (mirrors PreviewDepreciationRunQuery exactly)
/// (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, Lifecycle - "Preview a
/// Run").</summary>
public sealed record PreviewRevaluationRunQuery(
    ExchangeDifferenceType DifferenceType,
    Guid FiscalPeriodId,
    DateOnly RevaluationDate,
    RevaluationScopeType ScopeType,
    Guid? ScopeCurrencyId,
    IReadOnlyList<Guid> ScopeAccountIds,
    IReadOnlyList<RevaluationSettlementRequest> Settlements) : IQuery<RevaluationPreviewDto>;

public sealed class PreviewRevaluationRunQueryHandler(RevaluationPreviewService previewService, ICurrentUserContext currentUser)
    : IRequestHandler<PreviewRevaluationRunQuery, RevaluationPreviewDto>
{
    public async Task<RevaluationPreviewDto> Handle(PreviewRevaluationRunQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        return await previewService.PreviewAsync(
            companyId, request.DifferenceType, request.FiscalPeriodId, request.RevaluationDate, request.ScopeType, request.ScopeCurrencyId,
            request.ScopeAccountIds, request.Settlements, cancellationToken);
    }
}
