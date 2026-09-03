using ERP.BuildingBlocks.Application;
using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;
using ERP.Modules.Finance.Application.FixedAssets.Commands.AcquireFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Commands.CreateAssetCategory;
using ERP.Modules.Finance.Application.FixedAssets.Commands.CreateFixedAsset;
using ERP.Modules.Finance.Application.FixedAssets.Commands.SubmitFixedAssetCapitalization;
using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Domain.FixedAssets;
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
using IDepreciationRunRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationRunRepository;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.IntegrationTests.Depreciation;

/// <summary>
/// Shared real-MediatR-container/real-SQLite-backed-repository setup for the Depreciation Management pipeline
/// integration tests - mirrors FixedAssetIntegrationTestBase exactly, extended with the Depreciation
/// Schedule/Run repositories, Application services, and Run number generator this sprint adds.
/// </summary>
public abstract class DepreciationIntegrationTestBase : IDisposable
{
    protected readonly FinanceDbContextFactory DbFactory = new();
    protected static readonly Guid TenantId = Guid.NewGuid();
    protected static readonly Guid CompanyId = Guid.NewGuid();
    protected static readonly Guid ActorId = Guid.NewGuid();
    protected static readonly Guid CurrencyId = Guid.NewGuid();
    protected static readonly DateOnly EffectiveDate = new(2026, 1, 1);
    protected static readonly DateOnly AcquisitionDate = new(2026, 1, 1);
    protected static readonly DateOnly PostingDate = new(2026, 1, 1);
    private const string CapitalizationTargetModule = "Finance.FixedAssetCapitalization";
    protected readonly ServiceProvider Provider;

    protected DepreciationIntegrationTestBase()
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
        services.AddScoped<IDepreciationScheduleRepository, DepreciationScheduleRepository>();
        services.AddScoped<IDepreciationRunRepository, DepreciationRunRepository>();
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

        // Registered even though these tests never exercise AP/AR/Cash/Bank/Budget/Voucher-Submit: publishing
        // the shared ApprovalOutcomeAnnounced notification broadcasts to every
        // INotificationHandler<ApprovalOutcomeAnnounced> in the assembly - MediatR must be able to construct
        // all of them; each still correctly no-ops on TargetModule mismatch.
        services.AddScoped<ISupplierInvoiceRepository, SupplierInvoiceRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsPayable.ISupplierNoteRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.SupplierNoteRepository>();
        services.AddScoped<IPurchaseDocumentValidationService>(_ => Mock.Of<IPurchaseDocumentValidationService>());
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository, CustomerInvoiceRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerNoteRepository, CustomerNoteRepository>();
        services.AddScoped<ICustomerValidationService>(_ => Mock.Of<ICustomerValidationService>());
        services.AddScoped<ISalesDocumentValidationService>(_ => Mock.Of<ISalesDocumentValidationService>());
        services.AddScoped<ERP.Modules.Finance.Domain.Cash.ICashAccountRepository, CashAccountRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository, CashTransactionRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Bank.IBankAccountRepository, BankAccountRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository, BankTransactionRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.BudgetDefinitionRepository>();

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
        services.AddScoped<ERP.Modules.Finance.Application.FixedAssets.Services.FixedAssetPostingService>();
        services.AddScoped<ERP.Modules.Finance.Application.Depreciation.Services.DepreciationPostingService>();
        services.AddScoped<ERP.Modules.Finance.Application.Depreciation.Services.DepreciationRunPreviewService>();
        services.AddScoped<ERP.Modules.Finance.Application.Depreciation.Services.DepreciationScheduleSuspensionService>();

        Provider = services.BuildServiceProvider();
    }

    protected sealed record DepreciationFixture(
        Guid AssetAccountId, Guid AccumulatedDepreciationAccountId, Guid DepreciationExpenseAccountId, Guid OffsetAccountId,
        Guid GainLossAccountId, Guid FirstPeriodId, Guid AssetCategoryId);

    /// <summary>Opens FY2026 (12 monthly Fiscal Periods), creates the Asset/Accumulated Depreciation/
    /// Depreciation Expense/Offset/Gain-Loss Accounts, and an AssetCategory with both Depreciation Accounts
    /// configured (Business Rule 11).</summary>
    protected async Task<DepreciationFixture> SetupAsync(ISender sender)
    {
        var assetAccountId = await sender.Send(new CreateAccountCommand(
            "1500", "Machinery and Equipment", AccountGroup.Asset, AccountCategory.FixedAsset, AccountType.MachineryEquipment, null, true,
            null, EffectiveDate, null));
        var accumulatedDepreciationAccountId = await sender.Send(new CreateAccountCommand(
            "1590", "Accumulated Depreciation - Machinery", AccountGroup.Asset, AccountCategory.FixedAsset, AccountType.AccumulatedDepreciation,
            null, true, null, EffectiveDate, null));
        var depreciationExpenseAccountId = await sender.Send(new CreateAccountCommand(
            "6500", "Depreciation Expense", AccountGroup.Expense, AccountCategory.OperatingExpense, AccountType.DepreciationExpense, null, true,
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

        var categoryId = await sender.Send(new CreateAssetCategoryCommand(
            "CAT-DEP-001", "Machinery", AssetClass.Machinery, assetAccountId, accumulatedDepreciationAccountId, depreciationExpenseAccountId, 12));

        return new DepreciationFixture(
            assetAccountId, accumulatedDepreciationAccountId, depreciationExpenseAccountId, offsetAccountId, gainLossAccountId, firstPeriodId,
            categoryId);
    }

    /// <summary>Create -> Acquire -> SubmitForCapitalization -> Workflow announces Approved(final) -> InService,
    /// mirroring FixedAssetCapitalizationPipelineEndToEndTests - the precondition every Depreciation Schedule
    /// requires (docs/specifications/usecases/finance/DepreciationManagement.md, Preconditions).</summary>
    protected async Task<Guid> CreateCapitalizedAssetAsync(
        ISender sender, IPublisher publisher, IFixedAssetRepository assetRepository, DepreciationFixture fixture, decimal capitalizedCost = 12_000m)
    {
        var assetId = await sender.Send(new CreateFixedAssetCommand("Forklift", fixture.AssetCategoryId, null, "Warehouse A", null, "John Doe", null));
        await sender.Send(new AcquireFixedAssetCommand(assetId, AcquisitionDate, capitalizedCost, null, null, CurrencyId));
        await sender.Send(new SubmitFixedAssetCapitalizationCommand(assetId, fixture.FirstPeriodId, PostingDate, fixture.OffsetAccountId));

        var submitted = await assetRepository.GetByIdAsync(assetId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, CapitalizationTargetModule, assetId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        return assetId;
    }

    public void Dispose()
    {
        Provider.Dispose();
        DbFactory.Dispose();
    }
}
