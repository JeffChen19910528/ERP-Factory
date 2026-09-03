using BudgetCategory = global::ERP.Modules.Finance.Domain.Budget.BudgetCategory;

namespace ERP.Modules.Finance.Application.Budget.Dtos;

public sealed record BudgetLineDto(
    Guid Id, Guid AccountId, Guid FiscalPeriodId, Guid? DepartmentId, string? CostCenter, string? Project, Guid? CurrencyId,
    decimal Amount, string Category);

public sealed record BudgetVersionDto(
    Guid Id, int VersionNumber, string Status, bool IsCurrent, Guid? CreatedFromVersionId, decimal TotalAmount,
    IReadOnlyList<BudgetLineDto> Lines);

public sealed record BudgetDefinitionDto(
    Guid Id, string Name, Guid FiscalYearId, string Scenario, string Status, string? Description, Guid? WorkflowInstanceId,
    string? RejectionReason, Guid CurrentVersionId, int CurrentVersionNumber, decimal CurrentVersionTotalAmount,
    IReadOnlyList<BudgetVersionDto> Versions);

/// <summary>Line creation payload shared by AddBudgetLine and the bulk AllocateLines command, so both funnel
/// through one identical set of invariants (docs/specifications/usecases/finance/BudgetManagement.md,
/// Business Rule 4).</summary>
public sealed record BudgetLineRequest(
    Guid AccountId, Guid FiscalPeriodId, Guid? DepartmentId, string? CostCenter, string? Project, Guid? CurrencyId, decimal Amount,
    BudgetCategory Category = BudgetCategory.Other);

/// <summary>One Account's planned versus posted figures. Actual comes from the LedgerBalance projection
/// alone, signed in the Account's own normal-balance direction - the identical convention Trial Balance
/// already uses (Business Rule 8).</summary>
public sealed record BudgetVsActualRowDto(
    Guid AccountId, string AccountCode, string AccountName, string AccountGroup, decimal BudgetAmount, decimal ActualAmount);

public sealed record BudgetVsActualDto(
    Guid BudgetDefinitionId, Guid BudgetVersionId, int VersionNumber, IReadOnlyList<BudgetVsActualRowDto> Rows,
    decimal TotalBudgetAmount, decimal TotalActualAmount);

/// <summary>Actual / Budget as a percentage, computed live from Budget vs Actual's own two numbers - never a
/// separately persisted metric, so it can never go stale (Business Rule 9).</summary>
public sealed record BudgetUtilizationRowDto(
    Guid AccountId, string AccountCode, string AccountName, string AccountGroup, decimal BudgetAmount, decimal ActualAmount,
    decimal UtilizationPercentage);

public sealed record BudgetUtilizationDto(
    Guid BudgetDefinitionId, Guid BudgetVersionId, int VersionNumber, IReadOnlyList<BudgetUtilizationRowDto> Rows,
    decimal TotalBudgetAmount, decimal TotalActualAmount, decimal TotalUtilizationPercentage);

/// <summary>Actual - Budget in absolute terms and as a percentage of Budget - a pure projection over Budget
/// vs Actual's own two numbers, no new persisted state (Business Rule 10).</summary>
public sealed record BudgetVarianceRowDto(
    Guid AccountId, string AccountCode, string AccountName, string AccountGroup, decimal BudgetAmount, decimal ActualAmount,
    decimal VarianceAmount, decimal VariancePercentage);

public sealed record BudgetVarianceDto(
    Guid BudgetDefinitionId, Guid BudgetVersionId, int VersionNumber, IReadOnlyList<BudgetVarianceRowDto> Rows,
    decimal TotalBudgetAmount, decimal TotalActualAmount, decimal TotalVarianceAmount, decimal TotalVariancePercentage);
