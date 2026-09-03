using ERP.BuildingBlocks.Application;
using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;
using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Infrastructure.ExternalServices;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.IntegrationTests.Closing;

/// <summary>
/// Shared real-MediatR-container/real-SQLite-backed-repository setup for the Financial Closing pipeline
/// integration tests - mirrors DepreciationIntegrationTestBase exactly, registering every repository the
/// Closing Checklist (ClosingReadinessService) and the Cash/Bank Business Rule 8 guard depend on so that
/// publishing ApprovalOutcomeAnnounced can construct every INotificationHandler in the assembly.
/// </summary>
public abstract class ClosingIntegrationTestBase : IDisposable
{
    protected readonly FinanceDbContextFactory DbFactory = new();
    protected static readonly Guid TenantId = Guid.NewGuid();
    protected static readonly Guid CompanyId = Guid.NewGuid();
    protected static readonly Guid ActorId = Guid.NewGuid();
    protected static readonly Guid CurrencyId = Guid.NewGuid();
    protected static readonly DateOnly EffectiveDate = new(2026, 1, 1);
    protected readonly ServiceProvider Provider;

    protected ClosingIntegrationTestBase()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(DbFactory.Context);
        services.AddScoped<ICurrentUserContext>(_ => new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice"));

        services.AddScoped<IUnitOfWork>(sp => new FinanceUnitOfWork(sp.GetRequiredService<FinanceDbContext>(), sp.GetRequiredService<IPublisher>()));
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IFiscalYearRepository, FiscalYearRepository>();
        services.AddScoped<IJournalEntryRepository, JournalEntryRepository>();
        services.AddScoped<ILedgerBalanceRepository, LedgerBalanceRepository>();
        services.AddScoped<IVoucherRepository, VoucherRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository, FixedAssetRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository, AssetCategoryRepository>();
        services.AddScoped<IAssetNumberGenerator, AssetNumberGenerator>();
        services.AddScoped<ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository, DepreciationScheduleRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository, DepreciationRunRepository>();
        services.AddScoped<IDepreciationRunNumberGenerator, DepreciationRunNumberGenerator>();
        services.AddScoped<IAccumulatedDepreciationQuery, ERP.Modules.Finance.Infrastructure.Persistence.Services.AccumulatedDepreciationQuery>();

        services.AddScoped<IDepartmentValidationService>(_ =>
        {
            var mock = new Mock<IDepartmentValidationService>();
            mock.Setup(d => d.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new DepartmentValidationResult(Exists: true, IsActive: true));
            return mock.Object;
        });

        services.AddScoped<ISupplierValidationService>(_ =>
        {
            var mock = new Mock<ISupplierValidationService>();
            mock.Setup(s => s.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new SupplierValidationResult(Exists: true, IsActive: true, "Acme Supplier"));
            return mock.Object;
        });

        services.AddScoped<ICurrencyValidationService>(_ =>
        {
            var mock = new Mock<ICurrencyValidationService>();
            mock.Setup(c => c.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CurrencyValidationResult(Exists: true, IsActive: true));
            return mock.Object;
        });

        services.AddScoped<IWorkflowService>(_ =>
        {
            var mock = new Mock<IWorkflowService>();
            mock.Setup(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => Guid.NewGuid());
            return mock.Object;
        });

        // Registered even though a given test may never exercise AP/AR/Cash/Bank/Budget/Voucher-Submit:
        // publishing the shared ApprovalOutcomeAnnounced notification broadcasts to every
        // INotificationHandler<ApprovalOutcomeAnnounced> in the assembly - MediatR must be able to construct
        // all of them; each still correctly no-ops on TargetModule mismatch.
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository, SupplierInvoiceRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsPayable.ISupplierNoteRepository, SupplierNoteRepository>();
        services.AddScoped<IPurchaseDocumentValidationService>(_ => Mock.Of<IPurchaseDocumentValidationService>());
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository, CustomerInvoiceRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerNoteRepository, CustomerNoteRepository>();
        services.AddScoped<ICustomerValidationService>(_ => Mock.Of<ICustomerValidationService>());
        services.AddScoped<ISalesDocumentValidationService>(_ => Mock.Of<ISalesDocumentValidationService>());
        services.AddScoped<ERP.Modules.Finance.Domain.Cash.ICashAccountRepository, CashAccountRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository, CashTransactionRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Cash.ICashPeriodClosingRepository, CashPeriodClosingRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Bank.IBankAccountRepository, BankAccountRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository, BankTransactionRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Bank.IBankPeriodClosingRepository, BankPeriodClosingRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository, BudgetDefinitionRepository>();

        services.AddScoped<ERP.Modules.Finance.Domain.Closing.IPeriodClosingRepository, PeriodClosingRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Closing.IYearEndClosingRepository, YearEndClosingRepository>();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(ERP.Modules.Finance.Application.DependencyInjection).Assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddScoped<ERP.Modules.Finance.Application.LedgerBalances.Services.LedgerBalancePostingService>();
        services.AddScoped<ERP.Modules.Finance.Application.Vouchers.Services.VoucherPostingService>();
        services.AddScoped<ERP.Modules.Finance.Domain.ExchangeDifference.IRevaluationRunRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.RevaluationRunRepository>();
        services.AddScoped<ERP.Modules.Finance.Application.ExchangeDifference.Services.ExchangeDifferencePostingService>();
        services.AddScoped<ERP.Modules.Finance.Application.AccountsPayable.Services.ThreeWayMatchingService>();
        services.AddScoped<ERP.Modules.Finance.Application.AccountsPayable.Services.AccountsPayablePostingService>();
        services.AddScoped<ERP.Modules.Finance.Application.AccountsReceivable.Services.InvoiceRequestMatchingService>();
        services.AddScoped<ERP.Modules.Finance.Application.AccountsReceivable.Services.AccountsReceivablePostingService>();
        services.AddScoped<ERP.Modules.Finance.Application.Cash.Services.CashPostingService>();
        services.AddScoped<ERP.Modules.Finance.Application.Cash.Services.CashTransactionAutoPostingService>();
        services.AddScoped<ERP.Modules.Finance.Application.Bank.Services.BankPostingService>();
        services.AddScoped<ERP.Modules.Finance.Application.Budget.Services.BudgetLineValidation>();
        services.AddScoped<ERP.Modules.Finance.Application.Budget.Services.BudgetActualResolver>();
        services.AddScoped<ERP.Modules.Finance.Application.FixedAssets.Services.FixedAssetPostingService>();
        services.AddScoped<ERP.Modules.Finance.Application.Depreciation.Services.DepreciationPostingService>();
        services.AddScoped<ERP.Modules.Finance.Application.Depreciation.Services.DepreciationRunPreviewService>();
        services.AddScoped<ERP.Modules.Finance.Application.Depreciation.Services.DepreciationScheduleSuspensionService>();
        services.AddScoped<ERP.Modules.Finance.Application.Closing.Services.ClosingReadinessService>();

        Provider = services.BuildServiceProvider();
    }

    protected sealed record ClosingFixture(Guid FiscalYearId, Guid CashGlAccountId, Guid BankGlAccountId, Guid CounterpartAccountId);

    /// <summary>Opens FY2026 (12 monthly Fiscal Periods) and creates a small Chart of Accounts sufficient to
    /// exercise every Cash/Bank Closing checklist item and the Cash/Bank Business Rule 8 guard.</summary>
    protected async Task<ClosingFixture> SetupAsync(ISender sender)
    {
        var cashGlAccountId = await sender.Send(new CreateAccountCommand(
            "1000", "Cash on Hand", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash, null, true, null, EffectiveDate, null));
        var bankGlAccountId = await sender.Send(new CreateAccountCommand(
            "1010", "Bank - Operating", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Bank, null, true, null, EffectiveDate, null));
        var counterpartAccountId = await sender.Send(new CreateAccountCommand(
            "6000", "Office Expense", AccountGroup.Expense, AccountCategory.OperatingExpense, AccountType.OtherOperatingExpense, null, true, null,
            EffectiveDate, null));

        var fiscalYearId = await sender.Send(new OpenFiscalYearCommand("FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12));

        return new ClosingFixture(fiscalYearId, cashGlAccountId, bankGlAccountId, counterpartAccountId);
    }

    public void Dispose()
    {
        Provider.Dispose();
        DbFactory.Dispose();
    }
}
