using System.Text;
using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Bank.Commands.CompleteBankReconciliation;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankAccount;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankDeposit;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankReconciliation;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankReconciliationAdjustment;
using ERP.Modules.Finance.Application.Bank.Commands.ImportBankStatement;
using ERP.Modules.Finance.Application.Bank.Commands.MatchBankReconciliationLine;
using ERP.Modules.Finance.Application.Bank.Commands.SubmitBankTransaction;
using ERP.Modules.Finance.Domain.Bank;
using ERP.Modules.Finance.Domain.Vouchers;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using IBankReconciliationRepository = global::ERP.Modules.Finance.Domain.Bank.IBankReconciliationRepository;
using IBankStatementRepository = global::ERP.Modules.Finance.Domain.Bank.IBankStatementRepository;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.IntegrationTests.Bank;

/// <summary>
/// Auto-match against a seeded set of Posted Bank Transactions and Statement Lines (exact match,
/// ambiguous-skip, no-match/outstanding); Manual Match; Reconciliation Adjustment creates a real Posted Bank
/// Transaction+Voucher; a full Import->Reconcile->Complete pipeline (docs/specifications/usecases/finance/
/// BankManagement.md's own Integration Test list).
/// </summary>
public class BankReconciliationMatchingTests : BankIntegrationTestBase
{
    private static byte[] Csv(string content) => Encoding.UTF8.GetBytes(content);

    private async Task<Guid> PostDepositAsync(ISender sender, IPublisher publisher, Guid bankAccountId, Guid counterpartAccountId, Guid fiscalPeriodId, string number, decimal amount, DateOnly date)
    {
        var transactionId = await sender.Send(new CreateBankDepositCommand(number, bankAccountId, amount, date, fiscalPeriodId, "Deposit", counterpartAccountId));
        await sender.Send(new SubmitBankTransactionCommand(transactionId));

        var bankTransactionRepository = Provider.GetRequiredService<IBankTransactionRepository>();
        var submitted = await bankTransactionRepository.GetByIdAsync(transactionId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, "Finance.BankTransaction", transactionId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        return transactionId;
    }

    [Fact]
    public async Task Create_Should_AutoMatch_ExactAmountDateAndReference()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (revenueAccountId, _, bankGlAccountId, _, firstPeriodId) = await SetupAsync(sender);

        var bankAccountId = await sender.Send(
            new CreateBankAccountCommand("BANK-010", "Operating", "Bank", null, "1234500001", null, null, bankGlAccountId, null, 0m, EffectiveDate));

        var transactionId = await PostDepositAsync(sender, publisher, bankAccountId, revenueAccountId, firstPeriodId, "BT-0010", 100m, new DateOnly(2026, 1, 5));

        var bankTransactionRepository = scope.ServiceProvider.GetRequiredService<IBankTransactionRepository>();
        var transaction = await bankTransactionRepository.GetByIdAsync(transactionId);
        transaction!.TransactionNumber.Should().Be("BT-0010");

        var csv = Csv($"Date,Description,Amount,Reference\n2026-01-05,Deposit,100.00,{transaction.TransactionNumber}\n");
        var importResult = await sender.Send(
            new ImportBankStatementCommand(bankAccountId, new DateOnly(2026, 1, 31), new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), 0m, 100m, "stmt.csv", csv));

        var reconciliationId = await sender.Send(new CreateBankReconciliationCommand(bankAccountId, importResult.BankStatementId));

        var reconciliationRepository = scope.ServiceProvider.GetRequiredService<IBankReconciliationRepository>();
        var reconciliation = await reconciliationRepository.GetByIdAsync(reconciliationId);

        var line = reconciliation!.Lines.Should().ContainSingle().Which;
        line.BankTransactionId.Should().Be(transactionId);
        line.MatchType.Should().Be(BankReconciliationLineMatchType.Auto);
        line.Cleared.Should().BeTrue();
    }

    [Fact]
    public async Task Create_Should_LeaveUnmatched_When_AmbiguousCandidates()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (revenueAccountId, _, bankGlAccountId, _, firstPeriodId) = await SetupAsync(sender);

        var bankAccountId = await sender.Send(
            new CreateBankAccountCommand("BANK-011", "Operating", "Bank", null, "1234500002", null, null, bankGlAccountId, null, 0m, EffectiveDate));

        await PostDepositAsync(sender, publisher, bankAccountId, revenueAccountId, firstPeriodId, "BT-0011", 100m, new DateOnly(2026, 1, 5));
        await PostDepositAsync(sender, publisher, bankAccountId, revenueAccountId, firstPeriodId, "BT-0012", 100m, new DateOnly(2026, 1, 5));

        // No Reference column supplied -> ambiguous between the two same-amount/same-date candidates.
        var csv = Csv("Date,Description,Amount,Reference\n2026-01-05,Deposit,100.00,\n");
        var importResult = await sender.Send(
            new ImportBankStatementCommand(bankAccountId, new DateOnly(2026, 1, 31), new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), 0m, 100m, "stmt.csv", csv));

        var reconciliationId = await sender.Send(new CreateBankReconciliationCommand(bankAccountId, importResult.BankStatementId));

        var reconciliationRepository = scope.ServiceProvider.GetRequiredService<IBankReconciliationRepository>();
        var reconciliation = await reconciliationRepository.GetByIdAsync(reconciliationId);

        reconciliation!.Lines.Should().ContainSingle(l => l.BankTransactionId == null);
    }

    [Fact]
    public async Task MatchLine_Should_ManuallyPair_UnmatchedStatementLine()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (revenueAccountId, _, bankGlAccountId, _, firstPeriodId) = await SetupAsync(sender);

        var bankAccountId = await sender.Send(
            new CreateBankAccountCommand("BANK-012", "Operating", "Bank", null, "1234500003", null, null, bankGlAccountId, null, 0m, EffectiveDate));

        var transactionId = await PostDepositAsync(sender, publisher, bankAccountId, revenueAccountId, firstPeriodId, "BT-0013", 100m, new DateOnly(2026, 1, 5));

        // Amount deliberately mismatched so auto-match leaves the Line Unmatched.
        var csv = Csv("Date,Description,Amount,Reference\n2026-01-05,Deposit,99.00,\n");
        var importResult = await sender.Send(
            new ImportBankStatementCommand(bankAccountId, new DateOnly(2026, 1, 31), new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), 0m, 99m, "stmt.csv", csv));

        var reconciliationId = await sender.Send(new CreateBankReconciliationCommand(bankAccountId, importResult.BankStatementId));

        var statementRepository = scope.ServiceProvider.GetRequiredService<IBankStatementRepository>();
        var statement = await statementRepository.GetByIdAsync(importResult.BankStatementId);
        var statementLineId = statement!.Lines.Single().Id;

        await sender.Send(new MatchBankReconciliationLineCommand(reconciliationId, statementLineId, transactionId));

        var reconciliationRepository = scope.ServiceProvider.GetRequiredService<IBankReconciliationRepository>();
        var reconciliation = await reconciliationRepository.GetByIdAsync(reconciliationId);
        var line = reconciliation!.Lines.Single();
        line.BankTransactionId.Should().Be(transactionId);
        line.MatchType.Should().Be(BankReconciliationLineMatchType.Manual);
    }

    [Fact]
    public async Task CreateAdjustment_Should_CreatePostedBankTransaction_And_MarkLineAdjusted()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (_, expenseAccountId, bankGlAccountId, _, firstPeriodId) = await SetupAsync(sender);

        var bankAccountId = await sender.Send(
            new CreateBankAccountCommand("BANK-013", "Operating", "Bank", null, "1234500004", null, null, bankGlAccountId, null, 100m, EffectiveDate));

        var csv = Csv("Date,Description,Amount,Reference\n2026-01-06,Bank Fee,-15.00,\n");
        var importResult = await sender.Send(
            new ImportBankStatementCommand(bankAccountId, new DateOnly(2026, 1, 31), new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), 100m, 85m, "stmt.csv", csv));

        var reconciliationId = await sender.Send(new CreateBankReconciliationCommand(bankAccountId, importResult.BankStatementId));

        var statementRepository = scope.ServiceProvider.GetRequiredService<IBankStatementRepository>();
        var statement = await statementRepository.GetByIdAsync(importResult.BankStatementId);
        var statementLineId = statement!.Lines.Single().Id;

        var newTransactionId = await sender.Send(
            new CreateBankReconciliationAdjustmentCommand(reconciliationId, statementLineId, "ADJ-0001", expenseAccountId, firstPeriodId));

        var bankTransactionRepository = scope.ServiceProvider.GetRequiredService<IBankTransactionRepository>();
        var adjustmentTransaction = await bankTransactionRepository.GetByIdAsync(newTransactionId);
        adjustmentTransaction!.TransactionType.Should().Be(BankTransactionType.Fee);
        adjustmentTransaction.Status.Should().Be(BankTransactionStatus.Posted);
        adjustmentTransaction.SourceReferenceType.Should().Be("Finance.BankReconciliation");

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(adjustmentTransaction.VoucherId!.Value);
        voucher!.Status.Should().Be(VoucherStatus.Posted);

        var reconciliationRepository = scope.ServiceProvider.GetRequiredService<IBankReconciliationRepository>();
        var reconciliation = await reconciliationRepository.GetByIdAsync(reconciliationId);
        var line = reconciliation!.Lines.Single();
        line.MatchType.Should().Be(BankReconciliationLineMatchType.Adjustment);
        line.BankTransactionId.Should().Be(newTransactionId);
    }

    [Fact]
    public async Task ImportReconcileComplete_Pipeline_Should_Complete_And_MarkTransactionReconciled()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (revenueAccountId, _, bankGlAccountId, _, firstPeriodId) = await SetupAsync(sender);

        var bankAccountId = await sender.Send(
            new CreateBankAccountCommand("BANK-014", "Operating", "Bank", null, "1234500005", null, null, bankGlAccountId, null, 0m, EffectiveDate));

        var transactionId = await PostDepositAsync(sender, publisher, bankAccountId, revenueAccountId, firstPeriodId, "BT-0020", 400m, new DateOnly(2026, 1, 10));

        var csv = Csv("Date,Description,Amount,Reference\n2026-01-10,Deposit,400.00,BT-0020\n");
        var importResult = await sender.Send(
            new ImportBankStatementCommand(bankAccountId, new DateOnly(2026, 1, 31), new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), 0m, 400m, "stmt.csv", csv));

        var reconciliationId = await sender.Send(new CreateBankReconciliationCommand(bankAccountId, importResult.BankStatementId));
        await sender.Send(new CompleteBankReconciliationCommand(reconciliationId));

        var reconciliationRepository = scope.ServiceProvider.GetRequiredService<IBankReconciliationRepository>();
        var completed = await reconciliationRepository.GetByIdAsync(reconciliationId);
        completed!.Status.Should().Be(BankReconciliationStatus.Completed);

        var bankTransactionRepository = scope.ServiceProvider.GetRequiredService<IBankTransactionRepository>();
        var reconciledTransaction = await bankTransactionRepository.GetByIdAsync(transactionId);
        reconciledTransaction!.BankStatementLineId.Should().NotBeNull();
    }
}
