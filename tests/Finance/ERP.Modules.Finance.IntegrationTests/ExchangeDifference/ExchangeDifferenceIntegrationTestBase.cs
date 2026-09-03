using ERP.BuildingBlocks.Application;
using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;
using ERP.Modules.Finance.Application.Vouchers.Commands.CreateVoucher;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Services;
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
using IRevaluationRunRepository = global::ERP.Modules.Finance.Domain.ExchangeDifference.IRevaluationRunRepository;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.IntegrationTests.ExchangeDifference;

/// <summary>
/// Shared real-MediatR-container/real-SQLite-backed-repository setup for the Exchange Difference Management
/// pipeline integration tests - mirrors DepreciationIntegrationTestBase exactly, extended with a mocked
/// IExchangeRateService (the module never stores rates itself - Business Rule 6) and the RevaluationRun
/// repository/number generator this sprint adds.
/// </summary>
public abstract class ExchangeDifferenceIntegrationTestBase : IDisposable
{
    protected readonly FinanceDbContextFactory DbFactory = new();
    protected static readonly Guid TenantId = Guid.NewGuid();
    protected static readonly Guid CompanyId = Guid.NewGuid();
    protected static readonly Guid ActorId = Guid.NewGuid();
    protected static readonly Guid CurrencyId = Guid.NewGuid();
    protected static readonly DateOnly EffectiveDate = new(2026, 1, 1);
    protected static readonly DateOnly PostingDate = new(2026, 1, 15);
    protected static readonly DateOnly RevaluationDate = new(2026, 1, 31);
    protected const decimal OpeningRate = 1.10m;
    protected const decimal ClosingRate = 1.20m;
    protected readonly ServiceProvider Provider;
    protected readonly Mock<IExchangeRateService> ExchangeRateServiceMock = new();

    protected ExchangeDifferenceIntegrationTestBase()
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
        services.AddScoped<IRevaluationRunRepository, RevaluationRunRepository>();
        services.AddScoped<IRevaluationRunNumberGenerator, RevaluationRunNumberGenerator>();

        // Rates are set up per-test via ExchangeRateServiceMock (Business Rule 6: never stored by Finance).
        services.AddScoped(_ => ExchangeRateServiceMock.Object);

        services.AddScoped<ERP.Modules.Finance.Domain.Cash.ICashAccountRepository, CashAccountRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository, CashTransactionRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Bank.IBankAccountRepository, BankAccountRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository, BankTransactionRepository>();

        services.AddScoped<ICurrencyValidationService>(_ => Mock.Of<ICurrencyValidationService>(
            c => c.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()) == Task.FromResult(new CurrencyValidationResult(true, true))));

        // ReturnsAsync(() => Guid.NewGuid()) - a lambda evaluated PER CALL, so two independent Runs Submitted
        // in the same test get two distinct WorkflowInstanceIds (Mock.Of's expression-tree form would instead
        // evaluate Guid.NewGuid() exactly once at setup time and return the same value forever, which would
        // make GetByWorkflowInstanceIdAsync ambiguous between two Runs).
        services.AddScoped<IWorkflowService>(_ =>
        {
            var mock = new Mock<IWorkflowService>();
            mock.Setup(w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(() => Guid.NewGuid());
            return mock.Object;
        });

        // Registered even though these tests never exercise AP/AR/Cash/Bank/Budget/Voucher-Submit: publishing
        // the shared ApprovalOutcomeAnnounced notification broadcasts to every
        // INotificationHandler<ApprovalOutcomeAnnounced> in the assembly - MediatR must be able to construct
        // all of them; each still correctly no-ops on TargetModule mismatch.
        services.AddScoped<ISupplierInvoiceRepository, SupplierInvoiceRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsPayable.ISupplierNoteRepository, SupplierNoteRepository>();
        services.AddScoped<IPurchaseDocumentValidationService>(_ => Mock.Of<IPurchaseDocumentValidationService>());
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository, CustomerInvoiceRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerNoteRepository, CustomerNoteRepository>();
        services.AddScoped<ICustomerValidationService>(_ => Mock.Of<ICustomerValidationService>());
        services.AddScoped<ISalesDocumentValidationService>(_ => Mock.Of<ISalesDocumentValidationService>());
        services.AddScoped<ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository, BudgetDefinitionRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository, AssetCategoryRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository, FixedAssetRepository>();
        services.AddScoped<IAssetNumberGenerator, AssetNumberGenerator>();
        services.AddScoped<ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository, DepreciationScheduleRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository, DepreciationRunRepository>();
        services.AddScoped<IDepreciationRunNumberGenerator, DepreciationRunNumberGenerator>();
        services.AddScoped<IAccumulatedDepreciationQuery, ERP.Modules.Finance.Infrastructure.Persistence.Services.AccumulatedDepreciationQuery>();
        services.AddScoped<IDepartmentValidationService>(_ => Mock.Of<IDepartmentValidationService>(
            d => d.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()) == Task.FromResult(new DepartmentValidationResult(true, true))));

        services.AddScoped<ERP.Modules.Finance.Domain.Closing.IPeriodClosingRepository, PeriodClosingRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Closing.IYearEndClosingRepository, YearEndClosingRepository>();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(ERP.Modules.Finance.Application.DependencyInjection).Assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddScoped<ERP.Modules.Finance.Application.LedgerBalances.Services.LedgerBalancePostingService>();
        services.AddScoped<VoucherPostingService>();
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
        services.AddScoped<ERP.Modules.Finance.Application.ExchangeDifference.Services.RevaluationPreviewService>();
        services.AddScoped<ERP.Modules.Finance.Application.ExchangeDifference.Services.ExchangeDifferencePostingService>();

        Provider = services.BuildServiceProvider();
    }

    protected sealed record ExchangeDifferenceFixture(
        Guid ForeignAssetAccountId, Guid OffsetAccountId, Guid ExchangeGainAccountId, Guid ExchangeLossAccountId, Guid FirstPeriodId);

    /// <summary>Opens FY2026 (12 monthly Fiscal Periods), creates a foreign-currency-denominated Asset Account
    /// (CurrencyId set - ChartOfAccounts.md Business Rule 8), an offset functional-currency Account, and
    /// Exchange Gain/Loss Accounts; then posts a real Voucher (1,000 debit on the foreign Account) so the
    /// Account carries a real LedgerBalance for Period 1 - the source of every foreign-currency balance
    /// (Preconditions).</summary>
    protected async Task<ExchangeDifferenceFixture> SetupAsync(ISender sender)
    {
        var foreignAssetAccountId = await sender.Send(new CreateAccountCommand(
            "1600", "Foreign Currency Receivable", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.AccountsReceivable,
            null, true, CurrencyId, EffectiveDate, null));
        var offsetAccountId = await sender.Send(new CreateAccountCommand(
            "4000", "Sales Revenue", AccountGroup.Revenue, AccountCategory.OperatingRevenue, AccountType.SalesRevenue, null, true, null,
            EffectiveDate, null));
        var gainAccountId = await sender.Send(new CreateAccountCommand(
            "7100", "Exchange Gain", AccountGroup.Revenue, AccountCategory.OtherRevenue, AccountType.OtherIncome, null, true, null,
            EffectiveDate, null));
        var lossAccountId = await sender.Send(new CreateAccountCommand(
            "7200", "Exchange Loss", AccountGroup.Expense, AccountCategory.OtherExpense, AccountType.OtherExpense, null, true, null,
            EffectiveDate, null));

        var fiscalYearId = await sender.Send(new OpenFiscalYearCommand("FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12));
        var fiscalYearRepository = Provider.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId);
        var firstPeriodId = fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).First().Id;

        var voucherId = await sender.Send(new CreateVoucherCommand(
            "V-SEED-0001", global::ERP.Modules.Finance.Domain.Vouchers.VoucherType.Journal, firstPeriodId, PostingDate, "Opening foreign balance",
            [
                new VoucherLineRequest(foreignAssetAccountId, 1000m, 0m, CurrencyId, "FC balance"),
                new VoucherLineRequest(offsetAccountId, 0m, 1000m, null, "Offset")
            ]));

        using (var scope = Provider.CreateScope())
        {
            var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
            var postingService = scope.ServiceProvider.GetRequiredService<VoucherPostingService>();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var voucher = await voucherRepository.GetByIdAsync(voucherId);
            await postingService.PostAsync(voucher!, ActorId, CancellationToken.None);
            voucherRepository.Update(voucher!);
            await unitOfWork.SaveChangesAsync(CancellationToken.None);
        }

        ExchangeRateServiceMock
            .Setup(x => x.GetRateAsOfAsync(CurrencyId, new DateOnly(2026, 1, 1), It.IsAny<CancellationToken>()))
            .ReturnsAsync(OpeningRate);
        ExchangeRateServiceMock
            .Setup(x => x.GetRateAsOfAsync(CurrencyId, RevaluationDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ClosingRate);

        return new ExchangeDifferenceFixture(foreignAssetAccountId, offsetAccountId, gainAccountId, lossAccountId, firstPeriodId);
    }

    public void Dispose()
    {
        Provider.Dispose();
        DbFactory.Dispose();
    }
}
