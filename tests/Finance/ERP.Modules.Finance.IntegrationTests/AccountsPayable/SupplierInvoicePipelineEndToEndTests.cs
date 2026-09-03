using ERP.BuildingBlocks.Application;
using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.AccountsPayable.Commands.CreateSupplierInvoice;
using ERP.Modules.Finance.Application.AccountsPayable.Commands.CreateSupplierNote;
using ERP.Modules.Finance.Application.AccountsPayable.Commands.RecordSupplierInvoicePayment;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashAccount;
using ERP.Modules.Finance.Application.AccountsPayable.Commands.SubmitSupplierInvoice;
using ERP.Modules.Finance.Application.AccountsPayable.Commands.SubmitSupplierNote;
using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;
using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Domain.AccountsPayable;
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
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using ISupplierInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierInvoiceRepository;
using ISupplierNoteRepository = global::ERP.Modules.Finance.Domain.AccountsPayable.ISupplierNoteRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;

namespace ERP.Modules.Finance.IntegrationTests.AccountsPayable;

/// <summary>
/// True end-to-end proof of the Accounts Payable pipeline against a real MediatR container and real
/// SQLite-backed repositories: Create -> Submit -> Workflow announces Approved (final) -> Approved, asserting
/// a real, Posted Voucher/JournalEntry/LedgerBalance were created exactly as a manual entry would - "AP
/// creates accounting vouchers through Finance's own existing services, AP never updates General Ledger
/// directly" (docs/specifications/usecases/finance/AccountsPayable.md's own Integration Test list). Also
/// covers the Reject path, RecordPayment, and a Credit Note pipeline.
/// </summary>
public class SupplierInvoicePipelineEndToEndTests : IDisposable
{
    private readonly FinanceDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.NewGuid();
    private static readonly DateOnly EffectiveDate = new(2026, 1, 1);
    private readonly ServiceProvider _provider;

    public SupplierInvoicePipelineEndToEndTests()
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
        services.AddScoped<ISupplierInvoiceRepository, SupplierInvoiceRepository>();
        services.AddScoped<ISupplierNoteRepository, SupplierNoteRepository>();
        services.AddScoped<ICashAccountRepository, ERP.Modules.Finance.Infrastructure.Persistence.Repositories.CashAccountRepository>();
        services.AddScoped<ICashTransactionRepository, ERP.Modules.Finance.Infrastructure.Persistence.Repositories.CashTransactionRepository>();
        services.AddScoped<ICurrencyValidationService>(_ => Mock.Of<ICurrencyValidationService>());
        services.AddScoped<IWorkflowService>(_ => Mock.Of<IWorkflowService>(
            w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
                == Task.FromResult(Guid.NewGuid())));
        services.AddScoped<ISupplierValidationService>(_ => Mock.Of<ISupplierValidationService>(
            s => s.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()) == Task.FromResult(new SupplierValidationResult(true, true, "Acme Supplier"))));
        services.AddScoped<IPurchaseDocumentValidationService>(_ => Mock.Of<IPurchaseDocumentValidationService>());

        // Registered even though this test never exercises AR: publishing the shared ApprovalOutcomeAnnounced
        // notification broadcasts to every INotificationHandler<ApprovalOutcomeAnnounced> in the assembly,
        // including CustomerInvoiceWorkflowOutcomeHandler/CustomerNoteWorkflowOutcomeHandler (docs/
        // specifications/usecases/finance/AccountsReceivable.md) - MediatR must be able to construct all of
        // them; each still correctly no-ops on TargetModule mismatch.
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.CustomerInvoiceRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerNoteRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.CustomerNoteRepository>();
        services.AddScoped<ERP.Modules.Finance.Application.Common.Ports.ICustomerValidationService>(
            _ => Mock.Of<ERP.Modules.Finance.Application.Common.Ports.ICustomerValidationService>());
        services.AddScoped<ERP.Modules.Finance.Application.Common.Ports.ISalesDocumentValidationService>(
            _ => Mock.Of<ERP.Modules.Finance.Application.Common.Ports.ISalesDocumentValidationService>());

        // Registered even though this test never exercises Bank Management: publishing the shared
        // ApprovalOutcomeAnnounced notification broadcasts to every INotificationHandler<ApprovalOutcomeAnnounced>
        // in the assembly - MediatR must be able to construct all of them, including BankTransactionWorkflowOutcomeHandler.
        services.AddScoped<IBankAccountRepository, ERP.Modules.Finance.Infrastructure.Persistence.Repositories.BankAccountRepository>();
        services.AddScoped<IBankTransactionRepository, ERP.Modules.Finance.Infrastructure.Persistence.Repositories.BankTransactionRepository>();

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

    private async Task<(Guid ExpenseAccountId, Guid PayableAccountId, Guid FirstPeriodId, Guid CashAccountId)> SetupAsync(ISender sender)
    {
        var expenseAccountId = await sender.Send(
            new CreateAccountCommand("5000", "Office Expense", AccountGroup.Expense, AccountCategory.OperatingExpense, AccountType.OtherOperatingExpense, null, true, null, EffectiveDate, null));
        var payableAccountId = await sender.Send(
            new CreateAccountCommand("2000", "Accounts Payable", AccountGroup.Liability, AccountCategory.CurrentLiability, AccountType.AccountsPayable, null, true, null, EffectiveDate, null));
        var cashGlAccountId = await sender.Send(
            new CreateAccountCommand("1000", "Cash on Hand", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash, null, true, null, EffectiveDate, null));
        var fiscalYearId = await sender.Send(new OpenFiscalYearCommand("FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12));

        var fiscalYearRepository = _provider.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId);
        var firstPeriodId = fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).First().Id;

        var cashAccountId = await sender.Send(
            new CreateCashAccountCommand("CASH-001", "Petty Cash Drawer", ERP.Modules.Finance.Domain.Cash.CashAccountType.Cash, cashGlAccountId, null, null, 0m));

        return (expenseAccountId, payableAccountId, firstPeriodId, cashAccountId);
    }

    [Fact]
    public async Task FullPipeline_Should_CreateSubmitAndApprove_When_WorkflowApprovesFinal()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (expenseAccountId, payableAccountId, firstPeriodId, cashAccountId) = await SetupAsync(sender);

        var invoiceId = await sender.Send(new CreateSupplierInvoiceCommand(
            "INV-0001", SupplierId, null, null, payableAccountId, firstPeriodId, new DateOnly(2026, 1, 15), new DateOnly(2026, 2, 14),
            "Office Rent", [new SupplierInvoiceLineRequest(expenseAccountId, 500m, null)]));

        await sender.Send(new SubmitSupplierInvoiceCommand(invoiceId));

        var invoiceRepository = scope.ServiceProvider.GetRequiredService<ISupplierInvoiceRepository>();
        var submitted = await invoiceRepository.GetByIdAsync(invoiceId);
        submitted!.Status.Should().Be(SupplierInvoiceStatus.PendingApproval);
        submitted.MatchStatus.Should().Be(SupplierInvoiceMatchStatus.NotMatched);
        submitted.WorkflowInstanceId.Should().NotBeNull();

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted.WorkflowInstanceId!.Value, "Finance.SupplierInvoice", invoiceId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var approved = await invoiceRepository.GetByIdAsync(invoiceId);
        approved!.Status.Should().Be(SupplierInvoiceStatus.Approved);
        approved.VoucherId.Should().NotBeNull();

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(approved.VoucherId!.Value);
        voucher.Should().NotBeNull();
        voucher!.Status.Should().Be(VoucherStatus.Posted);
        voucher.Lines.Should().Contain(l => l.AccountId == expenseAccountId && l.DebitAmount == 500m);
        voucher.Lines.Should().Contain(l => l.AccountId == payableAccountId && l.CreditAmount == 500m);

        var journalEntryRepository = scope.ServiceProvider.GetRequiredService<IJournalEntryRepository>();
        var journalEntry = await journalEntryRepository.GetByIdAsync(voucher.JournalEntryId!.Value);
        journalEntry!.Status.Should().Be(JournalEntryStatus.Posted);

        var ledgerBalanceRepository = scope.ServiceProvider.GetRequiredService<ILedgerBalanceRepository>();
        var payableBalance = await ledgerBalanceRepository.GetByAccountAndPeriodAsync(CompanyId, payableAccountId, firstPeriodId);
        payableBalance!.ClosingBalance.Should().Be(500m);

        await sender.Send(new RecordSupplierInvoicePaymentCommand(invoiceId, 200m, cashAccountId, new DateOnly(2026, 2, 1)));
        var afterPayment = await invoiceRepository.GetByIdAsync(invoiceId);
        afterPayment!.PaidAmount.Should().Be(200m);
        afterPayment.OutstandingAmount.Should().Be(300m);

        var cashTransactionRepository = scope.ServiceProvider.GetRequiredService<ICashTransactionRepository>();
        var cashTransactions = await cashTransactionRepository.GetUnreconciledPostedAsync(CompanyId, cashAccountId, new DateOnly(2026, 12, 31));
        cashTransactions.Should().Contain(t => t.SourceReferenceType == "Finance.SupplierInvoice" && t.SourceReferenceId == invoiceId && t.Amount == 200m);
    }

    [Fact]
    public async Task FullPipeline_Should_Reject_And_CreateNoVoucher_When_WorkflowRejects()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (expenseAccountId, payableAccountId, firstPeriodId, cashAccountId) = await SetupAsync(sender);

        var invoiceId = await sender.Send(new CreateSupplierInvoiceCommand(
            "INV-0002", SupplierId, null, null, payableAccountId, firstPeriodId, new DateOnly(2026, 1, 15), new DateOnly(2026, 2, 14),
            "Office Rent", [new SupplierInvoiceLineRequest(expenseAccountId, 300m, null)]));
        await sender.Send(new SubmitSupplierInvoiceCommand(invoiceId));

        var invoiceRepository = scope.ServiceProvider.GetRequiredService<ISupplierInvoiceRepository>();
        var submitted = await invoiceRepository.GetByIdAsync(invoiceId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, "Finance.SupplierInvoice", invoiceId.ToString(), IsApproved: false, IsFinal: true,
            Reason: "Price mismatch."));

        var rejected = await invoiceRepository.GetByIdAsync(invoiceId);
        rejected!.Status.Should().Be(SupplierInvoiceStatus.Rejected);
        rejected.RejectionReason.Should().Be("Price mismatch.");
        rejected.VoucherId.Should().BeNull();

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        (await voucherRepository.GetByIdAsync(Guid.NewGuid())).Should().BeNull();
    }

    [Fact]
    public async Task CreditNotePipeline_Should_PostReversingVoucher_When_Approved()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (expenseAccountId, payableAccountId, firstPeriodId, cashAccountId) = await SetupAsync(sender);

        var invoiceId = await sender.Send(new CreateSupplierInvoiceCommand(
            "INV-0003", SupplierId, null, null, payableAccountId, firstPeriodId, new DateOnly(2026, 1, 15), new DateOnly(2026, 2, 14),
            "Office Rent", [new SupplierInvoiceLineRequest(expenseAccountId, 400m, null)]));
        await sender.Send(new SubmitSupplierInvoiceCommand(invoiceId));

        var invoiceRepository = scope.ServiceProvider.GetRequiredService<ISupplierInvoiceRepository>();
        var submittedInvoice = await invoiceRepository.GetByIdAsync(invoiceId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submittedInvoice!.WorkflowInstanceId!.Value, "Finance.SupplierInvoice", invoiceId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var noteId = await sender.Send(new CreateSupplierNoteCommand(
            "CN-0001", SupplierNoteType.Credit, invoiceId, firstPeriodId, new DateOnly(2026, 1, 20), "Partial return",
            [new SupplierNoteLineRequest(expenseAccountId, 100m, null)]));
        await sender.Send(new SubmitSupplierNoteCommand(noteId));

        var noteRepository = scope.ServiceProvider.GetRequiredService<ISupplierNoteRepository>();
        var submittedNote = await noteRepository.GetByIdAsync(noteId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submittedNote!.WorkflowInstanceId!.Value, "Finance.SupplierNote", noteId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var approvedNote = await noteRepository.GetByIdAsync(noteId);
        approvedNote!.Status.Should().Be(SupplierNoteStatus.Approved);
        approvedNote.VoucherId.Should().NotBeNull();

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var noteVoucher = await voucherRepository.GetByIdAsync(approvedNote.VoucherId!.Value);
        noteVoucher!.Lines.Should().Contain(l => l.AccountId == payableAccountId && l.DebitAmount == 100m);
        noteVoucher.Lines.Should().Contain(l => l.AccountId == expenseAccountId && l.CreditAmount == 100m);

        var ledgerBalanceRepository = scope.ServiceProvider.GetRequiredService<ILedgerBalanceRepository>();
        var payableBalance = await ledgerBalanceRepository.GetByAccountAndPeriodAsync(CompanyId, payableAccountId, firstPeriodId);
        payableBalance!.ClosingBalance.Should().Be(300m);
    }

    public void Dispose()
    {
        _provider.Dispose();
        _dbFactory.Dispose();
    }
}
