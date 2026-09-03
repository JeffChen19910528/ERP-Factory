using ERP.BuildingBlocks.Application;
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
using IAssetCategoryRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;
using IBudgetDefinitionRepository = global::ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using ISupplierNoteRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierNoteRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.IntegrationTests.FixedAssets;

/// <summary>
/// Shared real-MediatR-container/real-SQLite-backed-repository setup for the Fixed Asset Management pipeline
/// integration tests - mirrors BudgetIntegrationTestBase's own DI wiring exactly, extended with the Fixed
/// Asset/Asset Category repositories, read stores and Application services. Also registers every other Finance
/// sub-feature's own repository/validation ports the same additive way BudgetIntegrationTestBase/
/// SupplierInvoicePipelineEndToEndTests already do: publishing the shared ApprovalOutcomeAnnounced notification
/// broadcasts to every INotificationHandler{ApprovalOutcomeAnnounced} in the assembly (10 total, including this
/// sprint's own FixedAssetCapitalizationWorkflowOutcomeHandler/FixedAssetDisposalWorkflowOutcomeHandler) -
/// MediatR must be able to construct all of them; each still correctly no-ops on TargetModule mismatch.
/// </summary>
public abstract class FixedAssetIntegrationTestBase : IDisposable
{
    protected readonly FinanceDbContextFactory DbFactory = new();
    protected static readonly Guid TenantId = Guid.NewGuid();
    protected static readonly Guid CompanyId = Guid.NewGuid();
    protected static readonly Guid ActorId = Guid.NewGuid();
    protected static readonly Guid CurrencyId = Guid.NewGuid();
    protected static readonly DateOnly EffectiveDate = new(2026, 1, 1);
    protected readonly ServiceProvider Provider;

    protected FixedAssetIntegrationTestBase()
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
        services.AddScoped<IFixedAssetRepository, FixedAssetRepository>();
        services.AddScoped<IAssetCategoryRepository, AssetCategoryRepository>();
        services.AddScoped<IAssetNumberGenerator, AssetNumberGenerator>();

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

        // Registered even though these tests never exercise AP/AR/Cash/Bank/Budget/Voucher-Submit: publishing
        // the shared ApprovalOutcomeAnnounced notification broadcasts to every
        // INotificationHandler<ApprovalOutcomeAnnounced> in the assembly - MediatR must be able to construct
        // all of them; each still correctly no-ops on TargetModule mismatch.
        services.AddScoped<ISupplierInvoiceRepository, SupplierInvoiceRepository>();
        services.AddScoped<ISupplierNoteRepository, SupplierNoteRepository>();
        services.AddScoped<IPurchaseDocumentValidationService>(_ => Mock.Of<IPurchaseDocumentValidationService>());
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository, CustomerInvoiceRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerNoteRepository, CustomerNoteRepository>();
        services.AddScoped<ICustomerValidationService>(_ => Mock.Of<ICustomerValidationService>());
        services.AddScoped<ISalesDocumentValidationService>(_ => Mock.Of<ISalesDocumentValidationService>());
        services.AddScoped<ERP.Modules.Finance.Domain.Cash.ICashAccountRepository, CashAccountRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository, CashTransactionRepository>();
        services.AddScoped<IBankAccountRepository, BankAccountRepository>();
        services.AddScoped<IBankTransactionRepository, BankTransactionRepository>();
        services.AddScoped<IBudgetDefinitionRepository, ERP.Modules.Finance.Infrastructure.Persistence.Repositories.BudgetDefinitionRepository>();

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
        // Also registered so MediatR can construct FixedAssetPostingService's own 4th constructor parameter,
        // IAccumulatedDepreciationQuery, and FixedAssetDisposalWorkflowOutcomeHandler's own added
        // DepreciationScheduleSuspensionService parameter (docs/specifications/usecases/finance/
        // DepreciationManagement.md, Integration Points).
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

    protected sealed record FixedAssetFixture(Guid AssetAccountId, Guid OffsetAccountId, Guid GainLossAccountId, Guid FirstPeriodId, Guid AssetCategoryId);

    protected async Task<FixedAssetFixture> SetupAsync(ISender sender)
    {
        var assetAccountId = await sender.Send(new CreateAccountCommand(
            "1500", "Machinery and Equipment", AccountGroup.Asset, AccountCategory.FixedAsset, AccountType.MachineryEquipment, null, true,
            null, EffectiveDate, null));
        var offsetAccountId = await sender.Send(new CreateAccountCommand(
            "1000", "Cash on Hand", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash, null, true, null, EffectiveDate, null));
        var gainLossAccountId = await sender.Send(new CreateAccountCommand(
            "7000", "Gain/Loss on Disposal", AccountGroup.Revenue, AccountCategory.OtherRevenue, AccountType.OtherIncome, null, true, null,
            EffectiveDate, null));

        var fiscalYearId = await sender.Send(new OpenFiscalYearCommand("FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12));
        var fiscalYearRepository = Provider.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId);
        var firstPeriodId = fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).First().Id;

        var categoryId = await sender.Send(new ERP.Modules.Finance.Application.FixedAssets.Commands.CreateAssetCategory.CreateAssetCategoryCommand(
            "CAT-001", "Machinery", ERP.Modules.Finance.Domain.FixedAssets.AssetClass.Machinery, assetAccountId, null, null, null));

        return new FixedAssetFixture(assetAccountId, offsetAccountId, gainLossAccountId, firstPeriodId, categoryId);
    }

    public void Dispose()
    {
        Provider.Dispose();
        DbFactory.Dispose();
    }
}
