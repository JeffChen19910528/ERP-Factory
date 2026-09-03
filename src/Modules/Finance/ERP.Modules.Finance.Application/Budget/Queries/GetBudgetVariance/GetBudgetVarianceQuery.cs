using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Budget.Dtos;
using ERP.Modules.Finance.Application.Budget.Services;
using ERP.SharedKernel.Context;
using MediatR;
using BudgetCategory = global::ERP.Modules.Finance.Domain.Budget.BudgetCategory;

namespace ERP.Modules.Finance.Application.Budget.Queries.GetBudgetVariance;

/// <summary>Actual - Budget in absolute terms, and the same difference as a percentage of Budget, over
/// exactly the grouping Budget vs Actual produces - a pure projection over its own two numbers, no new
/// persisted state (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 10). An Account
/// with a Budget Line but zero posted activity therefore reports Variance -Budget / -100%, never a null or an
/// error (Edge Cases).</summary>
public sealed record GetBudgetVarianceQuery(
    Guid BudgetDefinitionId, Guid? BudgetVersionId, Guid? FiscalPeriodId, Guid? DepartmentId, BudgetCategory? Category)
    : IQuery<BudgetVarianceDto>;

public sealed class GetBudgetVarianceQueryHandler(BudgetActualResolver resolver, ICurrentUserContext currentUser)
    : IRequestHandler<GetBudgetVarianceQuery, BudgetVarianceDto>
{
    public async Task<BudgetVarianceDto> Handle(GetBudgetVarianceQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var comparison = await resolver.ResolveAsync(
            companyId, request.BudgetDefinitionId,
            new BudgetComparisonFilter(request.BudgetVersionId, request.FiscalPeriodId, request.DepartmentId, request.Category),
            cancellationToken);

        var rows = comparison.Rows
            .Select(r => new BudgetVarianceRowDto(
                r.AccountId, r.AccountCode, r.AccountName, r.AccountGroup, r.BudgetAmount, r.ActualAmount,
                r.ActualAmount - r.BudgetAmount, BudgetPercentage.Of(r.ActualAmount - r.BudgetAmount, r.BudgetAmount)))
            .ToList();

        var totalVarianceAmount = comparison.TotalActualAmount - comparison.TotalBudgetAmount;

        return new BudgetVarianceDto(
            comparison.Definition.Id, comparison.Version.Id, comparison.Version.VersionNumber, rows,
            comparison.TotalBudgetAmount, comparison.TotalActualAmount, totalVarianceAmount,
            BudgetPercentage.Of(totalVarianceAmount, comparison.TotalBudgetAmount));
    }
}
