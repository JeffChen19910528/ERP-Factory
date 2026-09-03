using ERP.BuildingBlocks.Application;
using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;
using ERP.Modules.Finance.Application.Vouchers.Commands.CreateVoucher;
using ERP.Modules.Finance.Application.Vouchers.Commands.ReverseVoucher;
using ERP.Modules.Finance.Application.Vouchers.Commands.SubmitVoucher;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Domain.Accounts;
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

namespace ERP.Modules.Finance.IntegrationTests.Vouchers;

/// <summary>
/// True end-to-end proof of the Voucher pipeline against a real MediatR container and real SQLite-backed
/// repositories: Create -> Submit -> Workflow announces Approved (final) -> Posted, asserting a real,
/// Posted JournalEntry/LedgerBalance were created exactly as a manual entry would; the Reject path creates no
/// JournalEntry; the Reverse path creates a real reversing Voucher/JournalEntry/LedgerBalance triple
/// (docs/specifications/usecases/finance/Voucher.md's own Integration Test list).
/// </summary>
public class VoucherPipelineEndToEndTests : IDisposable
{
    private readonly FinanceDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly DateOnly EffectiveDate = new(2026, 1, 1);
    private readonly ServiceProvider _provider;

    public VoucherPipelineEndToEndTests()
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
        services.AddScoped<ICurrencyValidationService>(_ => Mock.Of<ICurrencyValidationService>());
        services.AddScoped<IWorkflowService>(_ => Mock.Of<IWorkflowService>(
            w => w.StartApprovalAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>())
                == Task.FromResult(Guid.NewGuid())));

        // Registered even though this test never exercises AP/AR: publishing the shared
        // ApprovalOutcomeAnnounced notification broadcasts to every INotificationHandler<ApprovalOutcomeAnnounced>
        // in the assembly, including SupplierInvoiceWorkflowOutcomeHandler/SupplierNoteWorkflowOutcomeHandler
        // (docs/specifications/usecases/finance/AccountsPayable.md) and CustomerInvoiceWorkflowOutcomeHandler/
        // CustomerNoteWorkflowOutcomeHandler (docs/specifications/usecases/finance/AccountsReceivable.md) -
        // MediatR must be able to construct all of them, not just the one this test cares about; each still
        // correctly no-ops on TargetModule mismatch.
        services.AddScoped<ISupplierInvoiceRepository, ERP.Modules.Finance.Infrastructure.Persistence.Repositories.SupplierInvoiceRepository>();
        services.AddScoped<ISupplierNoteRepository, ERP.Modules.Finance.Infrastructure.Persistence.Repositories.SupplierNoteRepository>();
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

        // Also registered even though this test never exercises Cash: publishing the shared
        // ApprovalOutcomeAnnounced notification broadcasts to every INotificationHandler<ApprovalOutcomeAnnounced>
        // in the assembly, including CashTransactionWorkflowOutcomeHandler (docs/specifications/usecases/
        // finance/CashManagement.md) - MediatR must be able to construct it; it still correctly no-ops on
        // TargetModule mismatch.
        services.AddScoped<ERP.Modules.Finance.Domain.Cash.ICashAccountRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.CashAccountRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.CashTransactionRepository>();

        // Also registered even though this test never exercises Bank Management: publishing the shared
        // ApprovalOutcomeAnnounced notification broadcasts to every INotificationHandler<ApprovalOutcomeAnnounced>
        // in the assembly, including BankTransactionWorkflowOutcomeHandler (docs/specifications/usecases/
        // finance/BankManagement.md) - MediatR must be able to construct it; it still correctly no-ops on
        // TargetModule mismatch.
        services.AddScoped<ERP.Modules.Finance.Domain.Bank.IBankAccountRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.BankAccountRepository>();
        services.AddScoped<ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository,
            ERP.Modules.Finance.Infrastructure.Persistence.Repositories.BankTransactionRepository>();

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

    private async Task<(Guid CashAccountId, Guid ExpenseAccountId, Guid FirstPeriodId)> SetupAsync(ISender sender)
    {
        var cashAccountId = await sender.Send(
            new CreateAccountCommand("1000", "Cash", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash, null, true, null, EffectiveDate, null));
        var expenseAccountId = await sender.Send(
            new CreateAccountCommand("5000", "Office Expense", AccountGroup.Expense, AccountCategory.OperatingExpense, AccountType.OtherOperatingExpense, null, true, null, EffectiveDate, null));
        var fiscalYearId = await sender.Send(new OpenFiscalYearCommand("FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12));

        var fiscalYearRepository = _provider.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId);
        var firstPeriodId = fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).First().Id;

        return (cashAccountId, expenseAccountId, firstPeriodId);
    }

    private static List<VoucherLineRequest> BalancedLines(Guid debitAccountId, Guid creditAccountId, decimal amount) =>
        [new(debitAccountId, amount, 0, null, null), new(creditAccountId, 0, amount, null, null)];

    [Fact]
    public async Task FullPipeline_Should_CreateSubmitAndPost_When_WorkflowApprovesFinal()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (cashAccountId, expenseAccountId, firstPeriodId) = await SetupAsync(sender);

        var voucherId = await sender.Send(new CreateVoucherCommand(
            "PV-0001", VoucherType.Payment, firstPeriodId, new DateOnly(2026, 1, 15), "Office Rent",
            BalancedLines(expenseAccountId, cashAccountId, 500m)));

        await sender.Send(new SubmitVoucherCommand(voucherId));

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var submitted = await voucherRepository.GetByIdAsync(voucherId);
        submitted!.Status.Should().Be(VoucherStatus.PendingApproval);
        submitted.WorkflowInstanceId.Should().NotBeNull();

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted.WorkflowInstanceId!.Value, "Finance.Voucher", voucherId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var posted = await voucherRepository.GetByIdAsync(voucherId);
        posted!.Status.Should().Be(VoucherStatus.Posted);
        posted.JournalEntryId.Should().NotBeNull();

        var journalEntryRepository = scope.ServiceProvider.GetRequiredService<IJournalEntryRepository>();
        var journalEntry = await journalEntryRepository.GetByIdAsync(posted.JournalEntryId!.Value);
        journalEntry.Should().NotBeNull();
        journalEntry!.Status.Should().Be(JournalEntryStatus.Posted);
        journalEntry.SourceReferenceType.Should().Be("Finance.Voucher");
        journalEntry.SourceReferenceId.Should().Be(voucherId);
        journalEntry.TotalDebit.Should().Be(500m);

        var ledgerBalanceRepository = scope.ServiceProvider.GetRequiredService<ILedgerBalanceRepository>();
        var expenseBalance = await ledgerBalanceRepository.GetByAccountAndPeriodAsync(CompanyId, expenseAccountId, firstPeriodId);
        expenseBalance!.ClosingBalance.Should().Be(500m);
    }

    [Fact]
    public async Task FullPipeline_Should_Reject_And_CreateNoJournalEntry_When_WorkflowRejects()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (cashAccountId, expenseAccountId, firstPeriodId) = await SetupAsync(sender);

        var voucherId = await sender.Send(new CreateVoucherCommand(
            "PV-0002", VoucherType.Payment, firstPeriodId, new DateOnly(2026, 1, 15), "Office Rent",
            BalancedLines(expenseAccountId, cashAccountId, 300m)));
        await sender.Send(new SubmitVoucherCommand(voucherId));

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var submitted = await voucherRepository.GetByIdAsync(voucherId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, "Finance.Voucher", voucherId.ToString(), IsApproved: false, IsFinal: true, Reason: "Missing receipt."));

        var rejected = await voucherRepository.GetByIdAsync(voucherId);
        rejected!.Status.Should().Be(VoucherStatus.Rejected);
        rejected.RejectionReason.Should().Be("Missing receipt.");
        rejected.JournalEntryId.Should().BeNull();

        var journalEntryRepository = scope.ServiceProvider.GetRequiredService<IJournalEntryRepository>();
        var entries = await journalEntryRepository.GetAllByCompanyAsync(CompanyId);
        entries.Should().BeEmpty();
    }

    [Fact]
    public async Task FullPipeline_Should_CreateReversingVoucherAndJournalEntry_When_Reversed()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (cashAccountId, expenseAccountId, firstPeriodId) = await SetupAsync(sender);

        var voucherId = await sender.Send(new CreateVoucherCommand(
            "PV-0003", VoucherType.Payment, firstPeriodId, new DateOnly(2026, 1, 15), "Office Rent",
            BalancedLines(expenseAccountId, cashAccountId, 200m)));
        await sender.Send(new SubmitVoucherCommand(voucherId));

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var submitted = await voucherRepository.GetByIdAsync(voucherId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, "Finance.Voucher", voucherId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var reversalId = await sender.Send(new ReverseVoucherCommand(voucherId, new DateOnly(2026, 1, 16)));

        var original = await voucherRepository.GetByIdAsync(voucherId);
        original!.Status.Should().Be(VoucherStatus.Reversed);

        var reversal = await voucherRepository.GetByIdAsync(reversalId);
        reversal!.Status.Should().Be(VoucherStatus.Posted);
        reversal.VoucherNumber.Should().Be("REV-PV-0003");
        reversal.SourceReferenceType.Should().Be("Finance.Voucher");
        reversal.SourceReferenceId.Should().Be(voucherId);
        reversal.JournalEntryId.Should().NotBeNull();

        var journalEntryRepository = scope.ServiceProvider.GetRequiredService<IJournalEntryRepository>();
        var reversalJournalEntry = await journalEntryRepository.GetByIdAsync(reversal.JournalEntryId!.Value);
        reversalJournalEntry!.Status.Should().Be(JournalEntryStatus.Posted);

        var ledgerBalanceRepository = scope.ServiceProvider.GetRequiredService<ILedgerBalanceRepository>();
        var expenseBalance = await ledgerBalanceRepository.GetByAccountAndPeriodAsync(CompanyId, expenseAccountId, firstPeriodId);
        expenseBalance!.ClosingBalance.Should().Be(0m);
    }

    public void Dispose()
    {
        _provider.Dispose();
        _dbFactory.Dispose();
    }
}
