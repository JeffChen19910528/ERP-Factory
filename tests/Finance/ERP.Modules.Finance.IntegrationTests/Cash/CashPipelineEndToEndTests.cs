using ERP.BuildingBlocks.Application;
using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Cash.Commands.CompleteCashReconciliation;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashAccount;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashAdjustment;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashPayment;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashReceipt;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashReconciliation;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashTransfer;
using ERP.Modules.Finance.Application.Cash.Commands.ReverseCashTransaction;
using ERP.Modules.Finance.Application.Cash.Commands.SubmitCashTransaction;
using ERP.Modules.Finance.Application.Cash.Commands.ToggleCashReconciliationLine;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;
using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Domain.Cash;
using ERP.Modules.Finance.Domain.JournalEntries;
using ERP.Modules.Finance.Domain.Vouchers;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;
using ICashReconciliationRepository = global::ERP.Modules.Finance.Domain.Cash.ICashReconciliationRepository;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using ISupplierNoteRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierNoteRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.IntegrationTests.Cash;

/// <summary>
/// True end-to-end proof of the Cash Management pipeline against a real MediatR container and real
/// SQLite-backed repositories: Create Cash Receipt -> Submit -> Workflow announces Approved (final) ->
/// Posted, asserting a real Voucher/JournalEntry/LedgerBalance were created exactly as a manual entry would
/// - "Cash never updates General Ledger directly, Journal Posting remains inside Finance"
/// (docs/specifications/usecases/finance/CashManagement.md's own Integration Test list). Also covers the
/// Reject path, a Cash Transfer's linked pair sharing one Voucher, a Cash Adjustment, Reverse, and a full
/// Cash Reconciliation -> Complete pipeline.
/// </summary>
public class CashPipelineEndToEndTests : IDisposable
{
    private readonly FinanceDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly DateOnly EffectiveDate = new(2026, 1, 1);
    private readonly ServiceProvider _provider;

    public CashPipelineEndToEndTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(_dbFactory.Context);
        services.AddScoped<ICurrentUserContext>(_ => new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice"));

        services.AddScoped<IUnitOfWork>(sp => new FinanceUnitOfWork(sp.GetRequiredService<FinanceDbContext>(), sp.GetRequiredService<IPublisher>()));
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IFiscalYearRepository, FiscalYearRepository>();
        services.AddScoped<IJournalEntryRepository, JournalEntryRepository>();
        services.AddScoped<ILedgerBalanceRepository, LedgerBalanceRepository>();
        services.AddScoped<IVoucherRepository, VoucherRepository>();
        services.AddScoped<ICashAccountRepository, CashAccountRepository>();
        services.AddScoped<ICashTransactionRepository, CashTransactionRepository>();
        services.AddScoped<ICashReconciliationRepository, CashReconciliationRepository>();

        // Registered even though this test never exercises Bank Management: publishing the shared
        // ApprovalOutcomeAnnounced notification broadcasts to every INotificationHandler<ApprovalOutcomeAnnounced>
        // in the assembly - MediatR must be able to construct all of them, including BankTransactionWorkflowOutcomeHandler.
        services.AddScoped<IBankAccountRepository, ERP.Modules.Finance.Infrastructure.Persistence.Repositories.BankAccountRepository>();
        services.AddScoped<IBankTransactionRepository, ERP.Modules.Finance.Infrastructure.Persistence.Repositories.BankTransactionRepository>();
        services.AddScoped<ICurrencyValidationService>(_ => Mock.Of<ICurrencyValidationService>());
        services.AddScoped<IWorkflowService>(_ => Mock.Of<IWorkflowService>(
            w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
                == Task.FromResult(Guid.NewGuid())));

        // Registered even though this test never exercises AP/AR: publishing the shared
        // ApprovalOutcomeAnnounced notification broadcasts to every INotificationHandler<ApprovalOutcomeAnnounced>
        // in the assembly - MediatR must be able to construct all of them; each still correctly no-ops on
        // TargetModule mismatch.
        services.AddScoped<ISupplierInvoiceRepository, SupplierInvoiceRepository>();
        services.AddScoped<ISupplierNoteRepository, SupplierNoteRepository>();
        services.AddScoped<ERP.Modules.Finance.Application.Common.Ports.ISupplierValidationService>(
            _ => Mock.Of<ERP.Modules.Finance.Application.Common.Ports.ISupplierValidationService>());
        services.AddScoped<ERP.Modules.Finance.Application.Common.Ports.IPurchaseDocumentValidationService>(
            _ => Mock.Of<ERP.Modules.Finance.Application.Common.Ports.IPurchaseDocumentValidationService>());
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.CustomerInvoiceRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerNoteRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.CustomerNoteRepository>();
        services.AddScoped<ERP.Modules.Finance.Application.Common.Ports.ICustomerValidationService>(
            _ => Mock.Of<ERP.Modules.Finance.Application.Common.Ports.ICustomerValidationService>());
        services.AddScoped<ERP.Modules.Finance.Application.Common.Ports.ISalesDocumentValidationService>(
            _ => Mock.Of<ERP.Modules.Finance.Application.Common.Ports.ISalesDocumentValidationService>());

        // Also registered even though this test never exercises Budget Management: publishing the shared
        // ApprovalOutcomeAnnounced notification broadcasts to every INotificationHandler<ApprovalOutcomeAnnounced>
        // in the assembly, including BudgetDefinitionWorkflowOutcomeHandler (docs/specifications/usecases/
        // finance/BudgetManagement.md) - MediatR must be able to construct it; it still correctly no-ops on
        // TargetModule mismatch.
        services.AddScoped<ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.BudgetDefinitionRepository>();

        // Also registered even though this test never exercises Fixed Asset Management: publishing the shared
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

        services.AddScoped<ERP.Modules.Finance.Domain.Cash.ICashPeriodClosingRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.CashPeriodClosingRepository>();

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

        _provider = services.BuildServiceProvider();
    }

    private async Task<(Guid RevenueAccountId, Guid ExpenseAccountId, Guid CashGlAccountId, Guid BankGlAccountId, Guid FirstPeriodId)>
        SetupAsync(ISender sender)
    {
        var revenueAccountId = await sender.Send(
            new CreateAccountCommand("4000", "Sales Revenue", AccountGroup.Revenue, AccountCategory.OperatingRevenue, AccountType.SalesRevenue, null, true, null, EffectiveDate, null));
        var expenseAccountId = await sender.Send(
            new CreateAccountCommand("5000", "Office Expense", AccountGroup.Expense, AccountCategory.OperatingExpense, AccountType.OtherOperatingExpense, null, true, null, EffectiveDate, null));
        var cashGlAccountId = await sender.Send(
            new CreateAccountCommand("1000", "Cash on Hand", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash, null, true, null, EffectiveDate, null));
        var bankGlAccountId = await sender.Send(
            new CreateAccountCommand("1010", "Bank Account", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Bank, null, true, null, EffectiveDate, null));
        var fiscalYearId = await sender.Send(new OpenFiscalYearCommand("FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12));

        var fiscalYearRepository = _provider.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId);
        var firstPeriodId = fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).First().Id;

        return (revenueAccountId, expenseAccountId, cashGlAccountId, bankGlAccountId, firstPeriodId);
    }

    [Fact]
    public async Task ReceiptPipeline_Should_CreateSubmitAndApprove_When_WorkflowApprovesFinal()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (revenueAccountId, _, cashGlAccountId, _, firstPeriodId) = await SetupAsync(sender);

        var cashAccountId = await sender.Send(
            new CreateCashAccountCommand("CASH-001", "Cash Drawer", CashAccountType.Cash, cashGlAccountId, null, null, 0m));

        var transactionId = await sender.Send(
            new CreateCashReceiptCommand("CR-0001", cashAccountId, 500m, new DateOnly(2026, 1, 15), firstPeriodId, "Cash Sale", revenueAccountId));
        await sender.Send(new SubmitCashTransactionCommand(transactionId));

        var cashTransactionRepository = scope.ServiceProvider.GetRequiredService<ICashTransactionRepository>();
        var submitted = await cashTransactionRepository.GetByIdAsync(transactionId);
        submitted!.Status.Should().Be(CashTransactionStatus.PendingApproval);
        submitted.WorkflowInstanceId.Should().NotBeNull();

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted.WorkflowInstanceId!.Value, "Finance.CashTransaction", transactionId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var posted = await cashTransactionRepository.GetByIdAsync(transactionId);
        posted!.Status.Should().Be(CashTransactionStatus.Posted);
        posted.VoucherId.Should().NotBeNull();

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(posted.VoucherId!.Value);
        voucher!.Status.Should().Be(VoucherStatus.Posted);
        voucher.Lines.Should().Contain(l => l.AccountId == cashGlAccountId && l.DebitAmount == 500m);
        voucher.Lines.Should().Contain(l => l.AccountId == revenueAccountId && l.CreditAmount == 500m);

        var journalEntryRepository = scope.ServiceProvider.GetRequiredService<IJournalEntryRepository>();
        var journalEntry = await journalEntryRepository.GetByIdAsync(voucher.JournalEntryId!.Value);
        journalEntry!.Status.Should().Be(JournalEntryStatus.Posted);

        var ledgerBalanceRepository = scope.ServiceProvider.GetRequiredService<ILedgerBalanceRepository>();
        var cashBalance = await ledgerBalanceRepository.GetByAccountAndPeriodAsync(CompanyId, cashGlAccountId, firstPeriodId);
        cashBalance!.ClosingBalance.Should().Be(500m);
    }

    [Fact]
    public async Task Pipeline_Should_Reject_And_CreateNoVoucher_When_WorkflowRejects()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (revenueAccountId, _, cashGlAccountId, _, firstPeriodId) = await SetupAsync(sender);

        var cashAccountId = await sender.Send(
            new CreateCashAccountCommand("CASH-002", "Cash Drawer", CashAccountType.Cash, cashGlAccountId, null, null, 0m));
        var transactionId = await sender.Send(
            new CreateCashReceiptCommand("CR-0002", cashAccountId, 100m, new DateOnly(2026, 1, 15), firstPeriodId, "Cash Sale", revenueAccountId));
        await sender.Send(new SubmitCashTransactionCommand(transactionId));

        var cashTransactionRepository = scope.ServiceProvider.GetRequiredService<ICashTransactionRepository>();
        var submitted = await cashTransactionRepository.GetByIdAsync(transactionId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, "Finance.CashTransaction", transactionId.ToString(), IsApproved: false, IsFinal: true,
            Reason: "Duplicate entry."));

        var rejected = await cashTransactionRepository.GetByIdAsync(transactionId);
        rejected!.Status.Should().Be(CashTransactionStatus.Rejected);
        rejected.RejectionReason.Should().Be("Duplicate entry.");
        rejected.VoucherId.Should().BeNull();
    }

    [Fact]
    public async Task TransferPipeline_Should_PostBothSides_ThroughOneSharedVoucher_Immediately()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (_, _, cashGlAccountId, bankGlAccountId, firstPeriodId) = await SetupAsync(sender);

        var cashAccountId = await sender.Send(
            new CreateCashAccountCommand("CASH-003", "Cash Drawer", CashAccountType.Cash, cashGlAccountId, null, null, 1000m));
        var bankAccountId = await sender.Send(
            new CreateCashAccountCommand("BANK-001", "Operating Bank", CashAccountType.Bank, bankGlAccountId, null, null, 0m));

        var transferOutId = await sender.Send(
            new CreateCashTransferCommand("TR-0001", cashAccountId, bankAccountId, 300m, new DateOnly(2026, 1, 20), firstPeriodId, "Deposit to bank"));

        var cashTransactionRepository = scope.ServiceProvider.GetRequiredService<ICashTransactionRepository>();
        var transferOut = await cashTransactionRepository.GetByIdAsync(transferOutId);
        transferOut!.TransactionType.Should().Be(CashTransactionType.TransferOut);
        transferOut.Status.Should().Be(CashTransactionStatus.Posted);
        transferOut.TransferGroupId.Should().NotBeNull();

        var transferIn = await cashTransactionRepository.GetTransferPairAsync(transferOut.TransferGroupId!.Value, transferOutId);
        transferIn.Should().NotBeNull();
        transferIn!.TransactionType.Should().Be(CashTransactionType.TransferIn);
        transferIn.Status.Should().Be(CashTransactionStatus.Posted);
        transferIn.VoucherId.Should().Be(transferOut.VoucherId);

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(transferOut.VoucherId!.Value);
        voucher!.Status.Should().Be(VoucherStatus.Posted);
        voucher.Lines.Should().Contain(l => l.AccountId == bankGlAccountId && l.DebitAmount == 300m);
        voucher.Lines.Should().Contain(l => l.AccountId == cashGlAccountId && l.CreditAmount == 300m);

        var reversalId = await sender.Send(new ReverseCashTransactionCommand(transferOutId, new DateOnly(2026, 1, 21)));

        var postedOut = await cashTransactionRepository.GetByIdAsync(transferOutId);
        postedOut!.Status.Should().Be(CashTransactionStatus.Reversed);

        var postedIn = await cashTransactionRepository.GetByIdAsync(transferIn.Id);
        postedIn!.Status.Should().Be(CashTransactionStatus.Reversed);

        var reversal = await cashTransactionRepository.GetByIdAsync(reversalId);
        reversal!.Status.Should().Be(CashTransactionStatus.Posted);

        var originalVoucher = await voucherRepository.GetByIdAsync(postedOut.VoucherId!.Value);
        originalVoucher!.Status.Should().Be(VoucherStatus.Reversed);
    }

    [Fact]
    public async Task AdjustmentPipeline_Should_Post_ThroughVoucher_When_Approved()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (_, expenseAccountId, cashGlAccountId, _, firstPeriodId) = await SetupAsync(sender);

        var cashAccountId = await sender.Send(
            new CreateCashAccountCommand("CASH-004", "Cash Drawer", CashAccountType.Cash, cashGlAccountId, null, null, 500m));
        var transactionId = await sender.Send(
            new CreateCashAdjustmentCommand(
                "ADJ-0001", cashAccountId, 20m, false, new DateOnly(2026, 1, 25), firstPeriodId, "Cash count shortage", expenseAccountId));
        await sender.Send(new SubmitCashTransactionCommand(transactionId));

        var cashTransactionRepository = scope.ServiceProvider.GetRequiredService<ICashTransactionRepository>();
        var submitted = await cashTransactionRepository.GetByIdAsync(transactionId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, "Finance.CashTransaction", transactionId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var posted = await cashTransactionRepository.GetByIdAsync(transactionId);
        posted!.Status.Should().Be(CashTransactionStatus.Posted);
        posted.IsIncrease.Should().BeFalse();

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(posted.VoucherId!.Value);
        voucher!.Lines.Should().Contain(l => l.AccountId == expenseAccountId && l.DebitAmount == 20m);
        voucher.Lines.Should().Contain(l => l.AccountId == cashGlAccountId && l.CreditAmount == 20m);
    }

    [Fact]
    public async Task ReconciliationPipeline_Should_Complete_When_ClearedBalanceMatchesStatement()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (revenueAccountId, _, cashGlAccountId, _, firstPeriodId) = await SetupAsync(sender);

        var cashAccountId = await sender.Send(
            new CreateCashAccountCommand("CASH-005", "Cash Drawer", CashAccountType.Cash, cashGlAccountId, null, null, 0m));
        var transactionId = await sender.Send(
            new CreateCashReceiptCommand("CR-0005", cashAccountId, 400m, new DateOnly(2026, 1, 10), firstPeriodId, "Cash Sale", revenueAccountId));
        await sender.Send(new SubmitCashTransactionCommand(transactionId));

        var cashTransactionRepository = scope.ServiceProvider.GetRequiredService<ICashTransactionRepository>();
        var submitted = await cashTransactionRepository.GetByIdAsync(transactionId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, "Finance.CashTransaction", transactionId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var reconciliationId = await sender.Send(new CreateCashReconciliationCommand(cashAccountId, new DateOnly(2026, 1, 31), 400m));
        var reconciliationRepository = scope.ServiceProvider.GetRequiredService<ICashReconciliationRepository>();
        var reconciliation = await reconciliationRepository.GetByIdAsync(reconciliationId);
        reconciliation!.Lines.Should().ContainSingle(l => l.CashTransactionId == transactionId);

        await sender.Send(new ToggleCashReconciliationLineCommand(reconciliationId, transactionId));
        await sender.Send(new CompleteCashReconciliationCommand(reconciliationId));

        var completed = await reconciliationRepository.GetByIdAsync(reconciliationId);
        completed!.Status.Should().Be(ReconciliationStatus.Completed);

        var reconciledTransaction = await cashTransactionRepository.GetByIdAsync(transactionId);
        reconciledTransaction!.CashReconciliationId.Should().Be(reconciliationId);
    }

    public void Dispose() => _dbFactory.Dispose();
}
