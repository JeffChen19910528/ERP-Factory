using ERP.BuildingBlocks.Application;
using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.AccountsReceivable.Commands.CancelCustomerInvoice;
using ERP.Modules.Finance.Application.AccountsReceivable.Commands.CreateCustomerInvoice;
using ERP.Modules.Finance.Application.AccountsReceivable.Commands.CreateCustomerNote;
using ERP.Modules.Finance.Application.AccountsReceivable.Commands.RecordCustomerInvoiceCollection;
using ERP.Modules.Finance.Application.Cash.Commands.CreateCashAccount;
using ERP.Modules.Finance.Application.AccountsReceivable.Commands.SubmitCustomerInvoice;
using ERP.Modules.Finance.Application.AccountsReceivable.Commands.SubmitCustomerNote;
using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;
using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Domain.AccountsReceivable;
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
using ICustomerInvoiceRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerInvoiceRepository;
using ICustomerNoteRepository = global::ERP.Modules.Finance.Domain.AccountsReceivable.ICustomerNoteRepository;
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

namespace ERP.Modules.Finance.IntegrationTests.AccountsReceivable;

/// <summary>
/// True end-to-end proof of the Accounts Receivable pipeline against a real MediatR container and real
/// SQLite-backed repositories: Create -> Submit -> Workflow announces Approved (final) -> Approved, asserting
/// a real, Posted Voucher/JournalEntry/LedgerBalance were created exactly as a manual entry would - "AR
/// creates accounting vouchers through Finance's own existing services, AR never updates General Ledger
/// directly" (docs/specifications/usecases/finance/AccountsReceivable.md's own Integration Test list). Also
/// covers the Reject path, RecordCollection, and a Credit Note pipeline.
/// </summary>
public class CustomerInvoicePipelineEndToEndTests : IDisposable
{
    private readonly FinanceDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly DateOnly EffectiveDate = new(2026, 1, 1);
    private readonly ServiceProvider _provider;

    public CustomerInvoicePipelineEndToEndTests()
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
        services.AddScoped<ICustomerInvoiceRepository, CustomerInvoiceRepository>();
        services.AddScoped<ICustomerNoteRepository, CustomerNoteRepository>();
        services.AddScoped<ICashAccountRepository, ERP.Modules.Finance.Infrastructure.Persistence.Repositories.CashAccountRepository>();
        services.AddScoped<ICashTransactionRepository, ERP.Modules.Finance.Infrastructure.Persistence.Repositories.CashTransactionRepository>();
        services.AddScoped<ICurrencyValidationService>(_ => Mock.Of<ICurrencyValidationService>());
        services.AddScoped<IWorkflowService>(_ => Mock.Of<IWorkflowService>(
            w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
                == Task.FromResult(Guid.NewGuid())));
        services.AddScoped<ICustomerValidationService>(_ => Mock.Of<ICustomerValidationService>(
            s => s.GetAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()) == Task.FromResult(new CustomerValidationResult(true, true, "Retail"))));
        services.AddScoped<ISalesDocumentValidationService>(_ => Mock.Of<ISalesDocumentValidationService>());

        // Also registered even though this test never exercises AP: publishing the shared
        // ApprovalOutcomeAnnounced notification broadcasts to every INotificationHandler<ApprovalOutcomeAnnounced>
        // in the assembly, including SupplierInvoiceWorkflowOutcomeHandler/SupplierNoteWorkflowOutcomeHandler
        // - MediatR must be able to construct all of them; each still correctly no-ops on TargetModule mismatch.
        services.AddScoped<ISupplierInvoiceRepository, SupplierInvoiceRepository>();
        services.AddScoped<ISupplierNoteRepository, SupplierNoteRepository>();
        services.AddScoped<ISupplierValidationService>(_ => Mock.Of<ISupplierValidationService>());
        services.AddScoped<IPurchaseDocumentValidationService>(_ => Mock.Of<IPurchaseDocumentValidationService>());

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

    private async Task<(Guid RevenueAccountId, Guid ReceivableAccountId, Guid FirstPeriodId, Guid CashAccountId)> SetupAsync(ISender sender)
    {
        var revenueAccountId = await sender.Send(
            new CreateAccountCommand("4000", "Sales Revenue", AccountGroup.Revenue, AccountCategory.OperatingRevenue, AccountType.SalesRevenue, null, true, null, EffectiveDate, null));
        var receivableAccountId = await sender.Send(
            new CreateAccountCommand("1100", "Accounts Receivable", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.AccountsReceivable, null, true, null, EffectiveDate, null));
        var cashGlAccountId = await sender.Send(
            new CreateAccountCommand("1000", "Cash on Hand", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash, null, true, null, EffectiveDate, null));
        var fiscalYearId = await sender.Send(new OpenFiscalYearCommand("FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12));

        var fiscalYearRepository = _provider.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId);
        var firstPeriodId = fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).First().Id;

        var cashAccountId = await sender.Send(
            new CreateCashAccountCommand("CASH-001", "Cash Drawer", ERP.Modules.Finance.Domain.Cash.CashAccountType.Cash, cashGlAccountId, null, null, 0m));

        return (revenueAccountId, receivableAccountId, firstPeriodId, cashAccountId);
    }

    [Fact]
    public async Task FullPipeline_Should_CreateSubmitAndApprove_When_WorkflowApprovesFinal()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (revenueAccountId, receivableAccountId, firstPeriodId, cashAccountId) = await SetupAsync(sender);

        var invoiceId = await sender.Send(new CreateCustomerInvoiceCommand(
            "CINV-0001", CustomerId, null, receivableAccountId, firstPeriodId, new DateOnly(2026, 1, 15), new DateOnly(2026, 2, 14),
            "Consulting Services", [new CustomerInvoiceLineRequest(revenueAccountId, 500m, null)]));

        await sender.Send(new SubmitCustomerInvoiceCommand(invoiceId));

        var invoiceRepository = scope.ServiceProvider.GetRequiredService<ICustomerInvoiceRepository>();
        var submitted = await invoiceRepository.GetByIdAsync(invoiceId);
        submitted!.Status.Should().Be(CustomerInvoiceStatus.PendingApproval);
        submitted.MatchStatus.Should().Be(CustomerInvoiceMatchStatus.NotMatched);
        submitted.WorkflowInstanceId.Should().NotBeNull();

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted.WorkflowInstanceId!.Value, "Finance.CustomerInvoice", invoiceId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var approved = await invoiceRepository.GetByIdAsync(invoiceId);
        approved!.Status.Should().Be(CustomerInvoiceStatus.Approved);
        approved.VoucherId.Should().NotBeNull();

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(approved.VoucherId!.Value);
        voucher.Should().NotBeNull();
        voucher!.Status.Should().Be(VoucherStatus.Posted);
        voucher.Lines.Should().Contain(l => l.AccountId == receivableAccountId && l.DebitAmount == 500m);
        voucher.Lines.Should().Contain(l => l.AccountId == revenueAccountId && l.CreditAmount == 500m);

        var journalEntryRepository = scope.ServiceProvider.GetRequiredService<IJournalEntryRepository>();
        var journalEntry = await journalEntryRepository.GetByIdAsync(voucher.JournalEntryId!.Value);
        journalEntry!.Status.Should().Be(JournalEntryStatus.Posted);

        var ledgerBalanceRepository = scope.ServiceProvider.GetRequiredService<ILedgerBalanceRepository>();
        var receivableBalance = await ledgerBalanceRepository.GetByAccountAndPeriodAsync(CompanyId, receivableAccountId, firstPeriodId);
        receivableBalance!.ClosingBalance.Should().Be(500m);

        await sender.Send(new RecordCustomerInvoiceCollectionCommand(invoiceId, 200m, cashAccountId, new DateOnly(2026, 2, 1)));
        var afterCollection = await invoiceRepository.GetByIdAsync(invoiceId);
        afterCollection!.ReceivedAmount.Should().Be(200m);
        afterCollection.OutstandingAmount.Should().Be(300m);

        var cashTransactionRepository = scope.ServiceProvider.GetRequiredService<ICashTransactionRepository>();
        var cashTransactions = await cashTransactionRepository.GetUnreconciledPostedAsync(CompanyId, cashAccountId, new DateOnly(2026, 12, 31));
        cashTransactions.Should().Contain(t => t.SourceReferenceType == "Finance.CustomerInvoice" && t.SourceReferenceId == invoiceId && t.Amount == 200m);
    }

    [Fact]
    public async Task FullPipeline_Should_Reject_And_CreateNoVoucher_When_WorkflowRejects()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (revenueAccountId, receivableAccountId, firstPeriodId, cashAccountId) = await SetupAsync(sender);

        var invoiceId = await sender.Send(new CreateCustomerInvoiceCommand(
            "CINV-0002", CustomerId, null, receivableAccountId, firstPeriodId, new DateOnly(2026, 1, 15), new DateOnly(2026, 2, 14),
            "Consulting Services", [new CustomerInvoiceLineRequest(revenueAccountId, 300m, null)]));
        await sender.Send(new SubmitCustomerInvoiceCommand(invoiceId));

        var invoiceRepository = scope.ServiceProvider.GetRequiredService<ICustomerInvoiceRepository>();
        var submitted = await invoiceRepository.GetByIdAsync(invoiceId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, "Finance.CustomerInvoice", invoiceId.ToString(), IsApproved: false, IsFinal: true,
            Reason: "Amount dispute."));

        var rejected = await invoiceRepository.GetByIdAsync(invoiceId);
        rejected!.Status.Should().Be(CustomerInvoiceStatus.Rejected);
        rejected.RejectionReason.Should().Be("Amount dispute.");
        rejected.VoucherId.Should().BeNull();
    }

    [Fact]
    public async Task CustomerInvoice_Should_Cancel_When_Draft()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (revenueAccountId, receivableAccountId, firstPeriodId, cashAccountId) = await SetupAsync(sender);

        var invoiceId = await sender.Send(new CreateCustomerInvoiceCommand(
            "CINV-CANCEL", CustomerId, null, receivableAccountId, firstPeriodId, new DateOnly(2026, 1, 15), new DateOnly(2026, 2, 14),
            "Consulting Services", [new CustomerInvoiceLineRequest(revenueAccountId, 100m, null)]));

        await sender.Send(new CancelCustomerInvoiceCommand(invoiceId));

        var invoiceRepository = scope.ServiceProvider.GetRequiredService<ICustomerInvoiceRepository>();
        var cancelled = await invoiceRepository.GetByIdAsync(invoiceId);
        cancelled!.Status.Should().Be(CustomerInvoiceStatus.Cancelled);
    }

    [Fact]
    public async Task CreditNotePipeline_Should_PostReversingVoucher_When_Approved()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (revenueAccountId, receivableAccountId, firstPeriodId, cashAccountId) = await SetupAsync(sender);

        var invoiceId = await sender.Send(new CreateCustomerInvoiceCommand(
            "CINV-0003", CustomerId, null, receivableAccountId, firstPeriodId, new DateOnly(2026, 1, 15), new DateOnly(2026, 2, 14),
            "Consulting Services", [new CustomerInvoiceLineRequest(revenueAccountId, 400m, null)]));
        await sender.Send(new SubmitCustomerInvoiceCommand(invoiceId));

        var invoiceRepository = scope.ServiceProvider.GetRequiredService<ICustomerInvoiceRepository>();
        var submittedInvoice = await invoiceRepository.GetByIdAsync(invoiceId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submittedInvoice!.WorkflowInstanceId!.Value, "Finance.CustomerInvoice", invoiceId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var noteId = await sender.Send(new CreateCustomerNoteCommand(
            "CCN-0001", CustomerNoteType.Credit, invoiceId, firstPeriodId, new DateOnly(2026, 1, 20), "Service adjustment",
            [new CustomerNoteLineRequest(revenueAccountId, 100m, null)]));
        await sender.Send(new SubmitCustomerNoteCommand(noteId));

        var noteRepository = scope.ServiceProvider.GetRequiredService<ICustomerNoteRepository>();
        var submittedNote = await noteRepository.GetByIdAsync(noteId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submittedNote!.WorkflowInstanceId!.Value, "Finance.CustomerNote", noteId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var approvedNote = await noteRepository.GetByIdAsync(noteId);
        approvedNote!.Status.Should().Be(CustomerNoteStatus.Approved);
        approvedNote.VoucherId.Should().NotBeNull();

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var noteVoucher = await voucherRepository.GetByIdAsync(approvedNote.VoucherId!.Value);
        noteVoucher!.Lines.Should().Contain(l => l.AccountId == receivableAccountId && l.CreditAmount == 100m);
        noteVoucher.Lines.Should().Contain(l => l.AccountId == revenueAccountId && l.DebitAmount == 100m);

        var ledgerBalanceRepository = scope.ServiceProvider.GetRequiredService<ILedgerBalanceRepository>();
        var receivableBalance = await ledgerBalanceRepository.GetByAccountAndPeriodAsync(CompanyId, receivableAccountId, firstPeriodId);
        receivableBalance!.ClosingBalance.Should().Be(300m);
    }

    public void Dispose()
    {
        _provider.Dispose();
        _dbFactory.Dispose();
    }
}
