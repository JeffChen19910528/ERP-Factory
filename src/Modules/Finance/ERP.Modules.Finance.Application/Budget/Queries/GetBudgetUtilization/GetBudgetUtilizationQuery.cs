using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Budget.Dtos;
using ERP.Modules.Finance.Application.Budget.Services;
using ERP.SharedKernel.Context;
using MediatR;
using BudgetCategory = global::ERP.Modules.Finance.Domain.Budget.BudgetCategory;

namespace ERP.Modules.Finance.Application.Budget.Queries.GetBudgetUtilization;

/// <summary>Actual / Budget as a percentage over exactly the grouping Budget vs Actual produces, computed
/// from the identical two numbers rather than a separately persisted metric - so it is always current and
/// can never go stale (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 9).</summary>
public sealed record GetBudgetUtilizationQuery(
    Guid BudgetDefinitionId, Guid? BudgetVersionId, Guid? FiscalPeriodId, Guid? DepartmentId, BudgetCategory? Category)
    : IQuery<BudgetUtilizationDto>;

public sealed class GetBudgetUtilizationQueryHandler(BudgetActualResolver resolver, ICurrentUserContext currentUser)
    : IRequestHandler<GetBudgetUtilizationQuery, BudgetUtilizationDto>
{
    public async Task<BudgetUtilizationDto> Handle(GetBudgetUtilizationQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var comparison = await resolver.ResolveAsync(
            companyId, request.BudgetDefinitionId,
            new BudgetComparisonFilter(request.BudgetVersionId, request.FiscalPeriodId, request.DepartmentId, request.Category),
            cancellationToken);

        var rows = comparison.Rows
            .Select(r => new BudgetUtilizationRowDto(
                r.AccountId, r.AccountCode, r.AccountName, r.AccountGroup, r.BudgetAmount, r.ActualAmount,
                BudgetPercentage.Of(r.ActualAmount, r.BudgetAmount)))
            .ToList();

        return new BudgetUtilizationDto(
            comparison.Definition.Id, comparison.Version.Id, comparison.Version.VersionNumber, rows,
            comparison.TotalBudgetAmount, comparison.TotalActualAmount,
            BudgetPercentage.Of(comparison.TotalActualAmount, comparison.TotalBudgetAmount));
    }
}
