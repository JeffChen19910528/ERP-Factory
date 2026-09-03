using ERP.Modules.Finance.Application.AccountsPayable.Queries.GetAccountsPayableAging;
using ERP.Modules.Finance.Application.AccountsPayable.Queries.GetVendorStatement;
using ERP.Modules.Finance.Application.AccountsPayable.Queries.SearchSupplierInvoices;
using ERP.Modules.Finance.Application.AccountsPayable.Queries.SearchSupplierNotes;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.GetAccountsReceivableAging;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.GetCustomerStatement;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.SearchCustomerInvoices;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.SearchCustomerNotes;
using ERP.Modules.Finance.Application.Accounts.Queries.SearchAccounts;
using ERP.Modules.Finance.Application.Bank.Queries.GetBankBalance;
using ERP.Modules.Finance.Application.Budget.Queries.SearchBudgetDefinitions;
using ERP.Modules.Finance.Application.Bank.Queries.GetBankRegister;
using ERP.Modules.Finance.Application.Bank.Queries.SearchBankAccounts;
using ERP.Modules.Finance.Application.Bank.Queries.SearchBankStatements;
using ERP.Modules.Finance.Application.Bank.Queries.SearchBankTransactions;
using ERP.Modules.Finance.Application.Closing.Queries.SearchPeriodClosings;
using ERP.Modules.Finance.Application.Closing.Queries.SearchYearEndClosings;
using ERP.Modules.Finance.Application.Cash.Queries.GetCashBalance;
using ERP.Modules.Finance.Application.Cash.Queries.GetCashRegister;
using ERP.Modules.Finance.Application.Cash.Queries.SearchCashAccounts;
using ERP.Modules.Finance.Application.Cash.Queries.SearchCashTransactions;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.Depreciation.Queries.SearchDepreciationRuns;
using ERP.Modules.Finance.Application.Depreciation.Queries.SearchDepreciationSchedules;
using ERP.Modules.Finance.Application.FixedAssets.Queries.SearchAssetCategories;
using ERP.Modules.Finance.Application.FixedAssets.Queries.SearchFixedAssets;
using ERP.Modules.Finance.Application.FiscalYears.Queries.SearchFiscalYears;
using ERP.Modules.Finance.Application.JournalEntries.Queries.GetJournalRegister;
using ERP.Modules.Finance.Application.JournalEntries.Queries.SearchJournalEntries;
using ERP.Modules.Finance.Application.PostingRules.Queries.SearchPostingRules;
using ERP.Modules.Finance.Application.Vouchers.Queries.SearchVouchers;
using ERP.Modules.Finance.Infrastructure.ExternalServices;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;
using ICustomerNoteRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerNoteRepository;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using IPostingRuleRepository = global::ERP.Modules.Finance.Domain.PostingRules.IPostingRuleRepository;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using ISupplierNoteRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierNoteRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;
using ICashPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Cash.ICashPeriodClosingRepository;
using ICashReconciliationRepository = global::ERP.Modules.Finance.Domain.Cash.ICashReconciliationRepository;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using IBankPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Bank.IBankPeriodClosingRepository;
using IBankReconciliationRepository = global::ERP.Modules.Finance.Domain.Bank.IBankReconciliationRepository;
using IBankStatementRepository = global::ERP.Modules.Finance.Domain.Bank.IBankStatementRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;
using IBudgetDefinitionRepository = global::ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository;
using IAssetCategoryRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;
using IDepreciationRunRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;
using IPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IPeriodClosingRepository;
using IYearEndClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IYearEndClosingRepository;
using IRevaluationRunRepository = global::ERP.Modules.Finance.Domain.ExchangeDifference.IRevaluationRunRepository;
using ERP.Modules.Finance.Application.ExchangeDifference.Queries.SearchRevaluationRuns;
using ITaxAccountMappingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxAccountMappingRepository;
using ITaxPostingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxPostingRepository;
using ITaxSettlementRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxSettlementRepository;
using ERP.Modules.Finance.Application.TaxPosting.Queries.SearchTaxAccountMappings;
using ERP.Modules.Finance.Application.TaxPosting.Queries.SearchTaxPostings;

namespace ERP.Modules.Finance.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFinanceInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<FinanceDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Finance") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "finance")));

        services.AddScoped<IUnitOfWork, FinanceUnitOfWork>();

        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IAccountSearchReadStore, AccountSearchReadStore>();

        services.AddScoped<IFiscalYearRepository, FiscalYearRepository>();
        services.AddScoped<IFiscalYearSearchReadStore, FiscalYearSearchReadStore>();

        services.AddScoped<IPostingRuleRepository, PostingRuleRepository>();
        services.AddScoped<IPostingRuleSearchReadStore, PostingRuleSearchReadStore>();

        services.AddScoped<IJournalEntryRepository, JournalEntryRepository>();
        services.AddScoped<IJournalEntrySearchReadStore, JournalEntrySearchReadStore>();
        services.AddScoped<IJournalRegisterReadStore, JournalRegisterReadStore>();

        services.AddScoped<ILedgerBalanceRepository, LedgerBalanceRepository>();

        services.AddScoped<IVoucherRepository, VoucherRepository>();
        services.AddScoped<IVoucherSearchReadStore, VoucherSearchReadStore>();

        services.AddScoped<ISupplierInvoiceRepository, SupplierInvoiceRepository>();
        services.AddScoped<ISupplierInvoiceSearchReadStore, SupplierInvoiceSearchReadStore>();
        services.AddScoped<ISupplierNoteRepository, SupplierNoteRepository>();
        services.AddScoped<ISupplierNoteSearchReadStore, SupplierNoteSearchReadStore>();
        services.AddScoped<IAccountsPayableAgingReadStore, AccountsPayableAgingReadStore>();
        services.AddScoped<IVendorStatementReadStore, VendorStatementReadStore>();

        services.AddScoped<ICustomerInvoiceRepository, CustomerInvoiceRepository>();
        services.AddScoped<ICustomerInvoiceSearchReadStore, CustomerInvoiceSearchReadStore>();
        services.AddScoped<ICustomerNoteRepository, CustomerNoteRepository>();
        services.AddScoped<ICustomerNoteSearchReadStore, CustomerNoteSearchReadStore>();
        services.AddScoped<IAccountsReceivableAgingReadStore, AccountsReceivableAgingReadStore>();
        services.AddScoped<ICustomerStatementReadStore, CustomerStatementReadStore>();

        services.AddScoped<ICashAccountRepository, CashAccountRepository>();
        services.AddScoped<ICashAccountSearchReadStore, CashAccountSearchReadStore>();
        services.AddScoped<ICashTransactionRepository, CashTransactionRepository>();
        services.AddScoped<ICashTransactionSearchReadStore, CashTransactionSearchReadStore>();
        services.AddScoped<ICashBalanceReadStore, CashBalanceReadStore>();
        services.AddScoped<ICashRegisterReadStore, CashRegisterReadStore>();
        services.AddScoped<ICashReconciliationRepository, CashReconciliationRepository>();
        services.AddScoped<ICashPeriodClosingRepository, CashPeriodClosingRepository>();

        services.AddScoped<IBankAccountRepository, BankAccountRepository>();
        services.AddScoped<IBankAccountSearchReadStore, BankAccountSearchReadStore>();
        services.AddScoped<IBankTransactionRepository, BankTransactionRepository>();
        services.AddScoped<IBankTransactionSearchReadStore, BankTransactionSearchReadStore>();
        services.AddScoped<IBankBalanceReadStore, BankBalanceReadStore>();
        services.AddScoped<IBankRegisterReadStore, BankRegisterReadStore>();
        services.AddScoped<IBankStatementRepository, BankStatementRepository>();
        services.AddScoped<IBankStatementSearchReadStore, BankStatementSearchReadStore>();
        services.AddScoped<IBankReconciliationRepository, BankReconciliationRepository>();
        services.AddScoped<IBankPeriodClosingRepository, BankPeriodClosingRepository>();

        services.AddScoped<IBudgetDefinitionRepository, BudgetDefinitionRepository>();
        services.AddScoped<IBudgetDefinitionSearchReadStore, BudgetDefinitionSearchReadStore>();

        services.AddScoped<IAssetCategoryRepository, AssetCategoryRepository>();
        services.AddScoped<IAssetCategorySearchReadStore, AssetCategorySearchReadStore>();
        services.AddScoped<IFixedAssetRepository, FixedAssetRepository>();
        services.AddScoped<IFixedAssetSearchReadStore, FixedAssetSearchReadStore>();
        services.AddScoped<IAssetNumberGenerator, AssetNumberGenerator>();

        services.AddScoped<IDepreciationScheduleRepository, DepreciationScheduleRepository>();
        services.AddScoped<IDepreciationScheduleSearchReadStore, DepreciationScheduleSearchReadStore>();
        services.AddScoped<IDepreciationRunRepository, DepreciationRunRepository>();
        services.AddScoped<IDepreciationRunSearchReadStore, DepreciationRunSearchReadStore>();
        services.AddScoped<IDepreciationRunNumberGenerator, DepreciationRunNumberGenerator>();
        services.AddScoped<IAccumulatedDepreciationQuery, ERP.Modules.Finance.Infrastructure.Persistence.Services.AccumulatedDepreciationQuery>();

        // Financial Closing's own repositories (docs/specifications/usecases/finance/FinancialClosing.md) -
        // both new, additive aggregates inside this same module.
        services.AddScoped<IPeriodClosingRepository, PeriodClosingRepository>();
        services.AddScoped<IPeriodClosingSearchReadStore, PeriodClosingSearchReadStore>();
        services.AddScoped<IYearEndClosingRepository, YearEndClosingRepository>();
        services.AddScoped<IYearEndClosingSearchReadStore, YearEndClosingSearchReadStore>();

        // Exchange Difference Management (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md)
        // - a new, additive aggregate inside this same module.
        services.AddScoped<IRevaluationRunRepository, RevaluationRunRepository>();
        services.AddScoped<IRevaluationRunSearchReadStore, RevaluationRunSearchReadStore>();
        services.AddScoped<IRevaluationRunNumberGenerator, RevaluationRunNumberGenerator>();

        // Tax Posting (docs/specifications/usecases/finance/TaxPosting.md) - new, additive aggregates inside
        // this same module, built on top of the Tax module's own master data and this module's own existing
        // Voucher/Journal/General Ledger/Financial Closing pipeline.
        services.AddScoped<ITaxAccountMappingRepository, TaxAccountMappingRepository>();
        services.AddScoped<ITaxAccountMappingSearchReadStore, TaxAccountMappingSearchReadStore>();
        services.AddScoped<ITaxPostingRepository, TaxPostingRepository>();
        services.AddScoped<ITaxPostingSearchReadStore, TaxPostingSearchReadStore>();
        services.AddScoped<ITaxSettlementRepository, TaxSettlementRepository>();
        services.AddScoped<ITaxPostingNumberGenerator, TaxPostingNumberGenerator>();
        services.AddScoped<ITaxSettlementNumberGenerator, TaxSettlementNumberGenerator>();

        // Named explicitly for the same reason as ICurrencyValidationService/IWorkflowService above - Sales
        // already registers its own same-named ITaxProfileService; this is Finance's own local copy.
        services.AddHttpClient<ITaxProfileService, HttpTaxProfileService>(
            "Finance.ITaxProfileService", (provider, client) =>
            {
                var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
                client.BaseAddress = new Uri(baseUrl);
            });

        // Named explicitly for the same reason as ICurrencyValidationService above - a module-local read-only
        // port over the Currency module's own public rate lookup, never a shared library or direct repository
        // reference (module-boundary-standard.md).
        services.AddHttpClient<IExchangeRateService, HttpExchangeRateService>(
            "Finance.IExchangeRateService", (provider, client) =>
            {
                var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
                client.BaseAddress = new Uri(baseUrl);
            });

        // Named explicitly: AddHttpClient<TClient,TImpl> keys registrations by type name only (ignoring
        // namespace), and Purchase/Sales/Inventory already register their own same-named
        // ICurrencyValidationService port - an unqualified call here would collide with those at host
        // startup (the same class of bug WarehouseManagement's own Infrastructure/DependencyInjection.cs
        // documents for IWarehouseValidationService).
        services.AddHttpClient<ICurrencyValidationService, HttpCurrencyValidationService>(
            "Finance.ICurrencyValidationService", (provider, client) =>
            {
                var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
                client.BaseAddress = new Uri(baseUrl);
            });

        // Named explicitly for the same reason - Purchase/Sales already register their own same-named
        // IWorkflowService/HttpWorkflowService pair (Inventory's own copy already set this
        // "{Module}.IWorkflowService" naming precedent).
        services.AddHttpClient<IWorkflowService, HttpWorkflowService>(
            "Finance.IWorkflowService", (provider, client) =>
            {
                var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
                client.BaseAddress = new Uri(baseUrl);
            });

        // Named explicitly for the same reason - Purchase already registers its own same-named
        // ISupplierValidationService; this is Finance's own local copy.
        services.AddHttpClient<ISupplierValidationService, HttpSupplierValidationService>(
            "Finance.ISupplierValidationService", (provider, client) =>
            {
                var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
                client.BaseAddress = new Uri(baseUrl);
            });

        services.AddHttpClient<IPurchaseDocumentValidationService, HttpPurchaseDocumentValidationService>(
            "Finance.IPurchaseDocumentValidationService", (provider, client) =>
            {
                var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
                client.BaseAddress = new Uri(baseUrl);
            });

        // Named explicitly for the same reason - Sales already registers its own same-named
        // ICustomerValidationService; this is Finance's own local copy.
        services.AddHttpClient<ICustomerValidationService, HttpCustomerValidationService>(
            "Finance.ICustomerValidationService", (provider, client) =>
            {
                var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
                client.BaseAddress = new Uri(baseUrl);
            });

        services.AddHttpClient<ISalesDocumentValidationService, HttpSalesDocumentValidationService>(
            "Finance.ISalesDocumentValidationService", (provider, client) =>
            {
                var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
                client.BaseAddress = new Uri(baseUrl);
            });

        // Named explicitly for the same reason - Purchase already registers its own same-named
        // IDepartmentValidationService; this is Finance's own local copy, first consumed by Budget Line's
        // optional Department dimension (docs/specifications/usecases/finance/BudgetManagement.md).
        services.AddHttpClient<IDepartmentValidationService, HttpDepartmentValidationService>(
            "Finance.IDepartmentValidationService", (provider, client) =>
            {
                var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
                client.BaseAddress = new Uri(baseUrl);
            });

        return services;
    }
}
