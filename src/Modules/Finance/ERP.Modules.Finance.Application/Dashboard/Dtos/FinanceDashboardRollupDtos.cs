namespace ERP.Modules.Finance.Application.Dashboard.Dtos;

/// <summary>
/// Thin, company-wide roll-up DTOs backing the Financial Dashboard sprint's own six Application-layer
/// queries (src/Modules/Finance/ERP.Modules.Finance.Application/Dashboard/Queries) and, in turn, the eleven
/// IReportDataProvider implementations registered into the generic Dashboard Framework/Reporting Engine.
/// Every one of these is a pure aggregation over an already-shipped Finance query/repository - none of them
/// recalculates accounting logic.
/// </summary>
public sealed record CashAccountBalanceLineDto(Guid CashAccountId, string AccountCode, string AccountName, decimal CurrentBalance);

public sealed record CashBalanceSummaryDto(IReadOnlyList<CashAccountBalanceLineDto> Accounts, decimal TotalBalance);

public sealed record BankAccountBalanceLineDto(Guid BankAccountId, string AccountCode, string AccountName, decimal CurrentBalance);

public sealed record BankBalanceSummaryDto(IReadOnlyList<BankAccountBalanceLineDto> Accounts, decimal TotalBalance);

public sealed record FixedAssetSummaryLineDto(Guid FixedAssetId, string AssetNumber, string AssetName, decimal TotalCost, decimal AccumulatedDepreciation, decimal NetBookValue);

public sealed record FixedAssetSummaryDto(
    IReadOnlyList<FixedAssetSummaryLineDto> Assets, int AssetCount, decimal TotalCost, decimal TotalAccumulatedDepreciation, decimal TotalNetBookValue);

public sealed record BudgetRollupLineDto(
    Guid BudgetDefinitionId, string BudgetDefinitionName, decimal BudgetAmount, decimal ActualAmount, decimal VarianceAmount);

public sealed record BudgetRollupDto(
    Guid FiscalPeriodId, IReadOnlyList<BudgetRollupLineDto> Definitions, decimal TotalBudgetAmount, decimal TotalActualAmount, decimal TotalVarianceAmount);

public sealed record TaxPositionLineDto(Guid TaxProfileId, decimal InputTax, decimal OutputTax, decimal NetTax);

public sealed record TaxPositionSummaryDto(
    Guid FiscalPeriodId, IReadOnlyList<TaxPositionLineDto> Profiles, decimal TotalInputTax, decimal TotalOutputTax, decimal TotalNetTax);

public sealed record FiscalPeriodStatusDto(Guid FiscalPeriodId, Guid FiscalYearId, int PeriodNumber, DateOnly StartDate, DateOnly EndDate, string Status);
