using ERP.BuildingBlocks.Application;
using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;
using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;
using IBudgetDefinitionRepository = global::ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using ISupplierNoteRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierNoteRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.IntegrationTests.Budget;

/// <summary>
/// Shared real-MediatR-container/real-SQLite-backed-repository setup for the Budget Management pipeline
/// integration tests - mirrors BankIntegrationTestBase's own DI wiring exactly, extended with the Budget
/// repository, read store and Application services. Each test method gets a fresh instance (xUnit default,
/// no IClassFixture) so every test starts from an empty database.
/// </summary>
public abstract class BudgetIntegrationTestBase : IDisposable
{
    protected readonly FinanceDbContextFactory DbFactory = new();
    protected static readonly Guid TenantId = Guid.NewGuid();
    protected static readonly Guid CompanyId = Guid.NewGuid();
    protected static readonly Guid ActorId = Guid.NewGuid();
    protected static readonly DateOnly EffectiveDate = new(2026, 1, 1);
    protected readonly ServiceProvider Provider;
    protected readonly Mock<IDepartmentValidationService> DepartmentValidation = new();

    protected BudgetIntegrationTestBase()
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
        services.AddScoped<IBudgetDefinitionRepository, BudgetDefinitionRepository>();

        DepartmentValidation
            .Setup(d => d.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DepartmentValidationResult(Exists: true, IsActive: true));
        services.AddScoped(_ => DepartmentValidation.Object);

        services.AddScoped<ICurrencyValidationService>(_ =>
        {
            var mock = new Mock<ICurrencyValidationService>();
            mock.Setup(c => c.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new CurrencyValidationResult(Exists: true, IsActive: true));
            return mock.Object;
        });

        services.AddScoped<IWorkflowService>(_ =>
        {
            // A real Mock<T>.Setup(...).ReturnsAsync(() => ...), not the Mock.Of(predicate) shorthand: the
            // Freeze/Revise cycle Submits more than once within a single scope and each Submit needs its own
            // distinct WorkflowInstanceId (the identical reason BankIntegrationTestBase documents).
            var mock = new Mock<IWorkflowService>();
            mock.Setup(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => Guid.NewGuid());
            return mock.Object;
        });

        // Registered even though these tests never exercise AP/AR/Cash/Bank: publishing the shared
        // ApprovalOutcomeAnnounced notification broadcasts to every INotificationHandler<ApprovalOutcomeAnnounced>
        // in the assembly - MediatR must be able to construct all of them; each still correctly no-ops on
        // TargetModule mismatch.
        services.AddScoped<ISupplierInvoiceRepository, SupplierInvoiceRepository>();
        services.AddScoped<ISupplierNoteRepository, SupplierNoteRepository>();
        services.AddScoped<ISupplierValidationService>(_ => Mock.Of<ISupplierValidationService>());
        services.AddScoped<IPurchaseDocumentValidationService>(_ => Mock.Of<IPurchaseDocumentValidationService>());
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository, CustomerInvoiceRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerNoteRepository, CustomerNoteRepository>();
        services.AddScoped<ICustomerValidationService>(_ => Mock.Of<ICustomerValidationService>());
        services.AddScoped<ISalesDocumentValidationService>(_ => Mock.Of<ISalesDocumentValidationService>());
        services.AddScoped<ERP.Modules.Finance.Domain.Cash.ICashAccountRepository, CashAccountRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository, CashTransactionRepository>();
        services.AddScoped<IBankAccountRepository, BankAccountRepository>();
        services.AddScoped<IBankTransactionRepository, BankTransactionRepository>();

        // Also registered even though these tests never exercise Fixed Asset Management: publishing the shared
        // ApprovalOutcomeAnnounced notification broadcasts to every INotificationHandler<ApprovalOutcomeAnnounced>
        // in the assembly, including FixedAssetCapitalizationWorkflowOutcomeHandler/
        // FixedAssetDisposalWorkflowOutcomeHandler (docs/specifications/usecases/finance/
        // FixedAssetManagement.md) - MediatR must be able to construct them; each still correctly no-ops on
        // TargetModule mismatch.
        services.AddScoped<ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.FixedAssetRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.AssetCategoryRepository>();

        services.AddScoped<ERP.Modules.Finance.Domain.Closing.IPeriodClosingRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.PeriodClosingRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Closing.IYearEndClosingRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.YearEndClosingRepository>();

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
        // Also registered even though this test never exercises Depreciation Management: FixedAssetPostingService
        // now takes a 4th constructor parameter, IAccumulatedDepreciationQuery (docs/specifications/usecases/
        // finance/DepreciationManagement.md, Integration Points), and FixedAssetDisposalWorkflowOutcomeHandler
        // now also takes DepreciationScheduleSuspensionService - MediatR must be able to construct both.
        services.AddScoped<ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.DepreciationScheduleRepository>();
        services.AddScoped<ERP.Modules.Finance.Application.Common.Ports.IAccumulatedDepreciationQuery,
            ERP.Modules.Finance.Infrastructure.Persistence.Services.AccumulatedDepreciationQuery>();
        services.AddScoped<ERP.Modules.Finance.Application.Depreciation.Services.DepreciationScheduleSuspensionService>();
        // DepreciationRunWorkflowOutcomeHandler is also a new INotificationHandler<ApprovalOutcomeAnnounced> -
        // MediatR must be able to construct it too (IDepreciationRunRepository/DepreciationPostingService).
        services.AddScoped<ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.DepreciationRunRepository>();
        services.AddScoped<ERP.Modules.Finance.Application.Depreciation.Services.DepreciationPostingService>();
        services.AddScoped<ERP.Modules.Finance.Application.FixedAssets.Services.FixedAssetPostingService>();

        Provider = services.BuildServiceProvider();
    }

    protected sealed record BudgetFixture(
        Guid ExpenseAccountId, Guid RevenueAccountId, Guid NonPostingAccountId, Guid FiscalYearId, Guid FirstPeriodId, Guid SecondPeriodId);

    protected async Task<BudgetFixture> SetupAsync(ISender sender)
    {
        var expenseAccountId = await sender.Send(new CreateAccountCommand(
            "5000", "Office Expense", AccountGroup.Expense, AccountCategory.OperatingExpense, AccountType.OtherOperatingExpense, null, true,
            null, EffectiveDate, null));
        var revenueAccountId = await sender.Send(new CreateAccountCommand(
            "4000", "Sales Revenue", AccountGroup.Revenue, AccountCategory.OperatingRevenue, AccountType.SalesRevenue, null, true, null,
            EffectiveDate, null));
        var nonPostingAccountId = await sender.Send(new CreateAccountCommand(
            "5", "Expense Header", AccountGroup.Expense, AccountCategory.OperatingExpense, AccountType.OtherOperatingExpense, null, false,
            null, EffectiveDate, null));

        var fiscalYearId = await sender.Send(new OpenFiscalYearCommand("FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12));

        var fiscalYearRepository = Provider.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId);
        var periods = fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).ToList();

        return new BudgetFixture(expenseAccountId, revenueAccountId, nonPostingAccountId, fiscalYearId, periods[0].Id, periods[1].Id);
    }

    /// <summary>Seeds the Actual side the way Journal/Voucher already would - through LedgerBalance's own
    /// public API, never a hand-written row - so Budget vs Actual is proven against real projection data
    /// (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 8).</summary>
    protected async Task SeedLedgerBalanceAsync(
        Guid accountId, Guid fiscalPeriodId, decimal debitTotal, decimal creditTotal, AccountGroup accountGroup)
    {
        var balance = ERP.Modules.Finance.Domain.LedgerBalances.LedgerBalance.CreateForFirstTouch(
            TenantId, CompanyId, accountId, fiscalPeriodId, openingBalance: 0m, ActorId);
        balance.ApplyPosting(debitTotal, creditTotal, accountGroup, ActorId);

        DbFactory.Context.LedgerBalances.Add(balance);
        await DbFactory.Context.SaveChangesAsync();
        DbFactory.Context.ChangeTracker.Clear();
    }

    public void Dispose()
    {
        Provider.Dispose();
        DbFactory.Dispose();
    }
}
