using ERP.BuildingBlocks.Application;
using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;
using ERP.Modules.Finance.Application.TaxPosting.Services;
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
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using ITaxAccountMappingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxAccountMappingRepository;
using ITaxPostingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxPostingRepository;
using ITaxSettlementRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxSettlementRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using TaxAccountMappingAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxAccountMapping;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;

namespace ERP.Modules.Finance.IntegrationTests.TaxPosting;

/// <summary>
/// Shared real-MediatR-container/real-SQLite-backed-repository setup for the Tax Posting pipeline integration
/// tests - mirrors ExchangeDifferenceIntegrationTestBase exactly, extended with a mocked ITaxProfileService (Tax
/// Posting never stores Tax rates itself) and the Tax Posting/Tax Account Mapping/Tax Settlement
/// repositories/number generators this sprint adds.
/// </summary>
public abstract class TaxPostingIntegrationTestBase : IDisposable
{
    protected readonly FinanceDbContextFactory DbFactory = new();
    protected static readonly Guid TenantId = Guid.NewGuid();
    protected static readonly Guid CompanyId = Guid.NewGuid();
    protected static readonly Guid ActorId = Guid.NewGuid();
    protected static readonly Guid TaxProfileId = Guid.NewGuid();
    protected static readonly DateOnly EffectiveDate = new(2026, 1, 1);
    protected static readonly DateOnly PostingDate = new(2026, 1, 15);
    protected const decimal TaxRatePercent = 10m;
    protected readonly ServiceProvider Provider;
    protected readonly Mock<ITaxProfileService> TaxProfileServiceMock = new();

    protected TaxPostingIntegrationTestBase()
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

        services.AddScoped<ITaxAccountMappingRepository, TaxAccountMappingRepository>();
        services.AddScoped<ITaxPostingRepository, TaxPostingRepository>();
        services.AddScoped<ITaxSettlementRepository, TaxSettlementRepository>();
        services.AddScoped<ITaxPostingNumberGenerator, TaxPostingNumberGenerator>();
        services.AddScoped<ITaxSettlementNumberGenerator, TaxSettlementNumberGenerator>();

        // Rates are set up per-test via TaxProfileServiceMock (Tax Posting never stores rates itself).
        services.AddScoped(_ => TaxProfileServiceMock.Object);

        // CreateAccountCommandHandler's own cross-module Currency validation port.
        services.AddScoped<ICurrencyValidationService>(_ => Mock.Of<ICurrencyValidationService>(
            c => c.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()) == Task.FromResult(new CurrencyValidationResult(true, true))));

        // Registered for the AP/AR-Approved-triggers-Tax-Posting event handler tests - a real invoice
        // aggregate must be persisted and reloaded for SupplierInvoiceApprovedTaxPostingHandler/
        // CustomerInvoiceApprovedTaxPostingHandler to act on.
        services.AddScoped<ISupplierInvoiceRepository, SupplierInvoiceRepository>();
        services.AddScoped<ICustomerInvoiceRepository, CustomerInvoiceRepository>();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(ERP.Modules.Finance.Application.DependencyInjection).Assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddScoped<ERP.Modules.Finance.Application.LedgerBalances.Services.LedgerBalancePostingService>();
        services.AddScoped<ERP.Modules.Finance.Application.Vouchers.Services.VoucherPostingService>();
        services.AddScoped<TaxPostingPostingService>();

        Provider = services.BuildServiceProvider();
    }

    protected sealed record TaxPostingFixture(
        Guid ExpenseAccountId, Guid PayableAccountId, Guid RevenueAccountId, Guid ReceivableAccountId, Guid InputTaxAccountId,
        Guid OutputTaxAccountId, Guid ClearingAccountId, Guid FirstPeriodId);

    /// <summary>Opens FY2026 (12 monthly Fiscal Periods), creates the Chart of Accounts a Tax Posting needs
    /// (an Expense/Payable pair for AP-shaped tests, a Revenue/Receivable pair for AR-shaped tests, Input/
    /// Output Tax Accounts, and a settlement clearing Account), and an active Tax Account Mapping for both
    /// directions. Sets up TaxProfileServiceMock to resolve a flat 10% rate for <see cref="TaxProfileId"/> on
    /// any date from <see cref="EffectiveDate"/> onward.</summary>
    protected async Task<TaxPostingFixture> SetupAsync(ISender sender)
    {
        var expenseAccountId = await sender.Send(new CreateAccountCommand(
            "5000", "Office Expense", AccountGroup.Expense, AccountCategory.OperatingExpense, AccountType.OtherOperatingExpense, null, true,
            null, EffectiveDate, null));
        var payableAccountId = await sender.Send(new CreateAccountCommand(
            "2000", "Accounts Payable", AccountGroup.Liability, AccountCategory.CurrentLiability, AccountType.AccountsPayable, null, true,
            null, EffectiveDate, null));
        var revenueAccountId = await sender.Send(new CreateAccountCommand(
            "4000", "Sales Revenue", AccountGroup.Revenue, AccountCategory.OperatingRevenue, AccountType.SalesRevenue, null, true, null,
            EffectiveDate, null));
        var receivableAccountId = await sender.Send(new CreateAccountCommand(
            "1200", "Accounts Receivable", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.AccountsReceivable, null, true,
            null, EffectiveDate, null));
        var inputTaxAccountId = await sender.Send(new CreateAccountCommand(
            "1400", "Input Tax Receivable", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.OtherCurrentAsset, null, true,
            null, EffectiveDate, null));
        var outputTaxAccountId = await sender.Send(new CreateAccountCommand(
            "2400", "Output Tax Payable", AccountGroup.Liability, AccountCategory.CurrentLiability, AccountType.TaxPayable, null, true,
            null, EffectiveDate, null));
        var clearingAccountId = await sender.Send(new CreateAccountCommand(
            "2450", "Tax Settlement Clearing", AccountGroup.Liability, AccountCategory.CurrentLiability, AccountType.OtherCurrentLiability,
            null, true, null, EffectiveDate, null));

        var fiscalYearId = await sender.Send(new OpenFiscalYearCommand("FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12));
        var fiscalYearRepository = Provider.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId);
        var firstPeriodId = fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).First().Id;

        using (var scope = Provider.CreateScope())
        {
            var mappingRepository = scope.ServiceProvider.GetRequiredService<ITaxAccountMappingRepository>();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

            mappingRepository.Add(TaxAccountMappingAggregate.Create(TenantId, CompanyId, TaxProfileId, TaxDirection.Input, inputTaxAccountId, ActorId));
            mappingRepository.Add(TaxAccountMappingAggregate.Create(TenantId, CompanyId, TaxProfileId, TaxDirection.Output, outputTaxAccountId, ActorId));
            await unitOfWork.SaveChangesAsync(CancellationToken.None);
        }

        TaxProfileServiceMock
            .Setup(x => x.GetRateAsOfAsync(TaxProfileId, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TaxRatePercent);

        return new TaxPostingFixture(
            expenseAccountId, payableAccountId, revenueAccountId, receivableAccountId, inputTaxAccountId, outputTaxAccountId,
            clearingAccountId, firstPeriodId);
    }

    public void Dispose()
    {
        Provider.Dispose();
        DbFactory.Dispose();
    }
}
