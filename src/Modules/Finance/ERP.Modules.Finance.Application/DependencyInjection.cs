using System.Reflection;
using ERP.BuildingBlocks.Application;
using ERP.Modules.Finance.Application.AccountsPayable.Services;
using ERP.Modules.Finance.Application.AccountsReceivable.Services;
using ERP.Modules.Finance.Application.Budget.Services;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.Modules.Finance.Application.Closing.Services;
using ERP.Modules.Finance.Application.Dashboard.Providers;
using ERP.Modules.Finance.Application.Depreciation.Services;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.Modules.Finance.Application.LedgerBalances.Services;
using ERP.Modules.Finance.Application.Reports.Providers;
using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.Modules.Reporting.Application.Providers;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Finance.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddFinanceApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddValidatorsFromAssembly(assembly);

        // Plain Application services (not IRequestHandler/INotificationHandler, so MediatR's own assembly
        // scan does not register them) - General Ledger's own Post/automatic-posting pipeline
        // (docs/specifications/usecases/finance/GeneralLedger.md).
        services.AddScoped<LedgerBalancePostingService>();
        services.AddScoped<AutomaticPostingResolver>();
        services.AddScoped<VoucherPostingService>();
        services.AddScoped<ThreeWayMatchingService>();
        services.AddScoped<AccountsPayablePostingService>();
        services.AddScoped<InvoiceRequestMatchingService>();
        services.AddScoped<AccountsReceivablePostingService>();
        services.AddScoped<CashPostingService>();
        services.AddScoped<CashTransactionAutoPostingService>();

        // Budget Management's own two plain Application services: Line validation (Account/Fiscal Period/
        // Department/Currency) and the shared Budget-vs-LedgerBalance comparison all three comparison
        // queries are computed from (docs/specifications/usecases/finance/BudgetManagement.md).
        services.AddScoped<BudgetLineValidation>();
        services.AddScoped<BudgetActualResolver>();

        // Fixed Asset Management's own posting service - the exclusive path a Fixed Asset ever creates a
        // real accounting Voucher through (docs/specifications/usecases/finance/FixedAssetManagement.md,
        // Business Rule 10).
        services.AddScoped<FixedAssetPostingService>();

        // Depreciation Management's own plain Application services (docs/specifications/usecases/finance/
        // DepreciationManagement.md) - the exclusive path a Depreciation Run ever creates a real accounting
        // Voucher through, the shared Preview/Create eligibility scan, and the Disposal-suspension hook
        // FixedAssetDisposalWorkflowOutcomeHandler now additively calls.
        services.AddScoped<DepreciationPostingService>();
        services.AddScoped<DepreciationRunPreviewService>();
        services.AddScoped<DepreciationScheduleSuspensionService>();

        // Financial Closing's own plain Application service - computes the fixed Closing Checklist against
        // every already-shipped Finance capability's own same-module repository (docs/specifications/
        // usecases/finance/FinancialClosing.md, Closing Checklist). Never creates a Journal Entry/Voucher.
        services.AddScoped<ClosingReadinessService>();

        // Tax Posting's own plain Application service (docs/specifications/usecases/finance/TaxPosting.md) -
        // the exclusive path a Tax Posting or a Tax Settlement ever creates a real accounting Voucher through.
        services.AddScoped<ERP.Modules.Finance.Application.TaxPosting.Services.TaxPostingPostingService>();

        // Financial Dashboard sprint - registers Finance's own eleven IReportDataProvider implementations
        // (src/Modules/Finance/ERP.Modules.Finance.Application/Dashboard/Providers) into the SAME
        // IReportDataProviderRegistry Reporting Engine's DI already builds, mirroring Dashboard.Application's
        // own ReportExecutionHistoryReportDataProvider registration exactly. Reporting/Dashboard's own files
        // are never modified - the registry resolves its IEnumerable<IReportDataProvider> lazily, on first
        // use, so registration order between modules never matters.
        services.AddScoped<IReportDataProvider, CashBalanceReportDataProvider>();
        services.AddScoped<IReportDataProvider, BankBalanceReportDataProvider>();
        services.AddScoped<IReportDataProvider, AccountsReceivableAgingReportDataProvider>();
        services.AddScoped<IReportDataProvider, AccountsPayableAgingReportDataProvider>();
        services.AddScoped<IReportDataProvider, IncomeStatementSummaryReportDataProvider>();
        services.AddScoped<IReportDataProvider, BudgetVsActualReportDataProvider>();
        services.AddScoped<IReportDataProvider, FixedAssetSummaryReportDataProvider>();
        services.AddScoped<IReportDataProvider, ExchangeGainLossReportDataProvider>();
        services.AddScoped<IReportDataProvider, TaxPositionReportDataProvider>();
        services.AddScoped<IReportDataProvider, ClosingStatusReportDataProvider>();
        services.AddScoped<IReportDataProvider, RecentActivityReportDataProvider>();

        // Financial Reports sprint - registers Finance's own five new Reports IReportDataProvider
        // implementations (src/Modules/Finance/ERP.Modules.Finance.Application/Reports/Providers) into the
        // SAME IReportDataProviderRegistry, mirroring the Financial Dashboard registration immediately above.
        // Income Statement needs no new provider here - a Financial Reports ReportDefinition can reference
        // the existing "Finance.IncomeStatementSummary" key (IncomeStatementSummaryReportDataProvider,
        // registered above) directly, since ReportDefinition/DashboardWidget share one ProviderKey registry.
        services.AddScoped<IReportDataProvider, TrialBalanceReportDataProvider>();
        services.AddScoped<IReportDataProvider, BalanceSheetReportDataProvider>();
        services.AddScoped<IReportDataProvider, CashFlowStatementReportDataProvider>();
        services.AddScoped<IReportDataProvider, GeneralLedgerDetailReportDataProvider>();
        services.AddScoped<IReportDataProvider, JournalRegisterReportDataProvider>();

        return services;
    }
}
