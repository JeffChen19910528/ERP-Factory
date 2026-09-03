using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankAccount;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankDeposit;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankFee;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankInterest;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankTransfer;
using ERP.Modules.Finance.Application.Bank.Commands.ReverseBankTransaction;
using ERP.Modules.Finance.Application.Bank.Commands.SubmitBankTransaction;
using ERP.Modules.Finance.Domain.Bank;
using ERP.Modules.Finance.Domain.JournalEntries;
using ERP.Modules.Finance.Domain.Vouchers;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;

namespace ERP.Modules.Finance.IntegrationTests.Bank;

/// <summary>
/// True end-to-end proof of the Bank Management pipeline against a real MediatR container and real
/// SQLite-backed repositories: Create Bank Deposit -> Submit -> Workflow announces Approved (final) ->
/// Posted, asserting a real Voucher/JournalEntry/LedgerBalance were created exactly as a manual entry would -
/// "Bank Management never updates General Ledger directly" (docs/specifications/usecases/finance/
/// BankManagement.md's own Integration Test list). Also covers the Reject path, a Bank Transfer's linked pair
/// sharing one Voucher plus a joint Reverse, and a Fee pipeline.
/// </summary>
public class BankPipelineEndToEndTests : BankIntegrationTestBase
{
    [Fact]
    public async Task DepositPipeline_Should_CreateSubmitAndApprove_When_WorkflowApprovesFinal()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (revenueAccountId, _, bankGlAccountId, _, firstPeriodId) = await SetupAsync(sender);

        var bankAccountId = await sender.Send(
            new CreateBankAccountCommand(
                "BANK-001", "Operating Account", "First National Bank", null, "1234567890", null, null, bankGlAccountId, null, 0m,
                EffectiveDate));

        var transactionId = await sender.Send(
            new CreateBankDepositCommand("BT-0001", bankAccountId, 500m, new DateOnly(2026, 1, 15), firstPeriodId, "Customer wire", revenueAccountId));
        await sender.Send(new SubmitBankTransactionCommand(transactionId));

        var bankTransactionRepository = scope.ServiceProvider.GetRequiredService<IBankTransactionRepository>();
        var submitted = await bankTransactionRepository.GetByIdAsync(transactionId);
        submitted!.Status.Should().Be(BankTransactionStatus.PendingApproval);
        submitted.WorkflowInstanceId.Should().NotBeNull();

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted.WorkflowInstanceId!.Value, "Finance.BankTransaction", transactionId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var posted = await bankTransactionRepository.GetByIdAsync(transactionId);
        posted!.Status.Should().Be(BankTransactionStatus.Posted);
        posted.VoucherId.Should().NotBeNull();

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(posted.VoucherId!.Value);
        voucher!.Status.Should().Be(VoucherStatus.Posted);
        voucher.Lines.Should().Contain(l => l.AccountId == bankGlAccountId && l.DebitAmount == 500m);
        voucher.Lines.Should().Contain(l => l.AccountId == revenueAccountId && l.CreditAmount == 500m);

        var journalEntryRepository = scope.ServiceProvider.GetRequiredService<IJournalEntryRepository>();
        var journalEntry = await journalEntryRepository.GetByIdAsync(voucher.JournalEntryId!.Value);
        journalEntry!.Status.Should().Be(JournalEntryStatus.Posted);

        var ledgerBalanceRepository = scope.ServiceProvider.GetRequiredService<ILedgerBalanceRepository>();
        var bankBalance = await ledgerBalanceRepository.GetByAccountAndPeriodAsync(CompanyId, bankGlAccountId, firstPeriodId);
        bankBalance!.ClosingBalance.Should().Be(500m);
    }

    [Fact]
    public async Task Pipeline_Should_Reject_And_CreateNoVoucher_When_WorkflowRejects()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (revenueAccountId, _, bankGlAccountId, _, firstPeriodId) = await SetupAsync(sender);

        var bankAccountId = await sender.Send(
            new CreateBankAccountCommand(
                "BANK-002", "Operating Account", "First National Bank", null, "1234567891", null, null, bankGlAccountId, null, 0m,
                EffectiveDate));
        var transactionId = await sender.Send(
            new CreateBankDepositCommand("BT-0002", bankAccountId, 100m, new DateOnly(2026, 1, 15), firstPeriodId, "Wire", revenueAccountId));
        await sender.Send(new SubmitBankTransactionCommand(transactionId));

        var bankTransactionRepository = scope.ServiceProvider.GetRequiredService<IBankTransactionRepository>();
        var submitted = await bankTransactionRepository.GetByIdAsync(transactionId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, "Finance.BankTransaction", transactionId.ToString(), IsApproved: false, IsFinal: true,
            Reason: "Duplicate entry."));

        var rejected = await bankTransactionRepository.GetByIdAsync(transactionId);
        rejected!.Status.Should().Be(BankTransactionStatus.Rejected);
        rejected.RejectionReason.Should().Be("Duplicate entry.");
        rejected.VoucherId.Should().BeNull();
    }

    [Fact]
    public async Task TransferPipeline_Should_PostBothSides_ThroughOneSharedVoucher_Immediately_AndReverseJointly()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (_, _, bankGlAccountId, secondBankGlAccountId, firstPeriodId) = await SetupAsync(sender);

        var sourceAccountId = await sender.Send(
            new CreateBankAccountCommand(
                "BANK-003", "Operating Account", "First National Bank", null, "1234567892", null, null, bankGlAccountId, null, 1000m,
                EffectiveDate));
        var destinationAccountId = await sender.Send(
            new CreateBankAccountCommand(
                "BANK-004", "Reserve Account", "First National Bank", null, "1234567893", null, null, secondBankGlAccountId, null, 0m,
                EffectiveDate));

        var transferOutId = await sender.Send(
            new CreateBankTransferCommand("TR-0001", sourceAccountId, destinationAccountId, 300m, new DateOnly(2026, 1, 20), firstPeriodId, "Sweep"));

        var bankTransactionRepository = scope.ServiceProvider.GetRequiredService<IBankTransactionRepository>();
        var transferOut = await bankTransactionRepository.GetByIdAsync(transferOutId);
        transferOut!.TransactionType.Should().Be(BankTransactionType.TransferOut);
        transferOut.Status.Should().Be(BankTransactionStatus.Posted);
        transferOut.TransferGroupId.Should().NotBeNull();

        var transferIn = await bankTransactionRepository.GetTransferPairAsync(transferOut.TransferGroupId!.Value, transferOutId);
        transferIn.Should().NotBeNull();
        transferIn!.TransactionType.Should().Be(BankTransactionType.TransferIn);
        transferIn.Status.Should().Be(BankTransactionStatus.Posted);
        transferIn.VoucherId.Should().Be(transferOut.VoucherId);

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(transferOut.VoucherId!.Value);
        voucher!.Status.Should().Be(VoucherStatus.Posted);
        voucher.Lines.Should().Contain(l => l.AccountId == secondBankGlAccountId && l.DebitAmount == 300m);
        voucher.Lines.Should().Contain(l => l.AccountId == bankGlAccountId && l.CreditAmount == 300m);

        var reversalId = await sender.Send(new ReverseBankTransactionCommand(transferOutId, new DateOnly(2026, 1, 21)));

        var postedOut = await bankTransactionRepository.GetByIdAsync(transferOutId);
        postedOut!.Status.Should().Be(BankTransactionStatus.Reversed);

        var postedIn = await bankTransactionRepository.GetByIdAsync(transferIn.Id);
        postedIn!.Status.Should().Be(BankTransactionStatus.Reversed);

        var reversal = await bankTransactionRepository.GetByIdAsync(reversalId);
        reversal!.Status.Should().Be(BankTransactionStatus.Posted);

        var originalVoucher = await voucherRepository.GetByIdAsync(postedOut.VoucherId!.Value);
        originalVoucher!.Status.Should().Be(VoucherStatus.Reversed);
    }

    [Fact]
    public async Task FeePipeline_Should_Post_ThroughVoucher_When_Approved()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (_, expenseAccountId, bankGlAccountId, _, firstPeriodId) = await SetupAsync(sender);

        var bankAccountId = await sender.Send(
            new CreateBankAccountCommand(
                "BANK-005", "Operating Account", "First National Bank", null, "1234567894", null, null, bankGlAccountId, null, 500m,
                EffectiveDate));
        var transactionId = await sender.Send(
            new CreateBankFeeCommand("FEE-0001", bankAccountId, 20m, new DateOnly(2026, 1, 25), firstPeriodId, "Monthly maintenance fee", expenseAccountId));
        await sender.Send(new SubmitBankTransactionCommand(transactionId));

        var bankTransactionRepository = scope.ServiceProvider.GetRequiredService<IBankTransactionRepository>();
        var submitted = await bankTransactionRepository.GetByIdAsync(transactionId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, "Finance.BankTransaction", transactionId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var posted = await bankTransactionRepository.GetByIdAsync(transactionId);
        posted!.Status.Should().Be(BankTransactionStatus.Posted);
        posted.IsIncrease.Should().BeFalse();

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(posted.VoucherId!.Value);
        voucher!.Lines.Should().Contain(l => l.AccountId == expenseAccountId && l.DebitAmount == 20m);
        voucher.Lines.Should().Contain(l => l.AccountId == bankGlAccountId && l.CreditAmount == 20m);
    }

    [Fact]
    public async Task InterestPipeline_Should_Post_ThroughVoucher_When_Approved()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var (revenueAccountId, _, bankGlAccountId, _, firstPeriodId) = await SetupAsync(sender);

        var bankAccountId = await sender.Send(
            new CreateBankAccountCommand(
                "BANK-006", "Operating Account", "First National Bank", null, "1234567895", null, null, bankGlAccountId, null, 500m,
                EffectiveDate));
        var transactionId = await sender.Send(
            new CreateBankInterestCommand("INT-0001", bankAccountId, 5m, new DateOnly(2026, 1, 28), firstPeriodId, "Interest earned", revenueAccountId));
        await sender.Send(new SubmitBankTransactionCommand(transactionId));

        var bankTransactionRepository = scope.ServiceProvider.GetRequiredService<IBankTransactionRepository>();
        var submitted = await bankTransactionRepository.GetByIdAsync(transactionId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, "Finance.BankTransaction", transactionId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var posted = await bankTransactionRepository.GetByIdAsync(transactionId);
        posted!.Status.Should().Be(BankTransactionStatus.Posted);
        posted.IsIncrease.Should().BeTrue();
    }
}
