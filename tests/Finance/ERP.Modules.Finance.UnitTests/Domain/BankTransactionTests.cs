using ERP.Modules.Finance.Domain.Bank;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class BankTransactionTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid BankAccountId = Guid.NewGuid();
    private static readonly Guid CounterpartAccountId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly TransactionDate = new(2026, 1, 15);

    private static BankTransaction Create(
        BankTransactionType type, string number = "BT-0001", decimal amount = 100m, Guid? counterpartBankAccountId = null,
        Guid? transferGroupId = null) =>
        BankTransaction.Create(
            TenantId, CompanyId, number, BankAccountId, type, amount, TransactionDate, FiscalPeriodId, "Test", CounterpartAccountId,
            counterpartBankAccountId, transferGroupId, sourceReferenceType: null, sourceReferenceId: null, ActorId);

    [Fact]
    public void Create_Should_Throw_When_AmountNotPositive()
    {
        var act = () => Create(BankTransactionType.Deposit, amount: 0m);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BANK_TRANSACTION_AMOUNT_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_TransactionNumberMissing()
    {
        var act = () => Create(BankTransactionType.Deposit, number: "  ");

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BANK_TRANSACTION_NUMBER_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_TransferMissingCounterpartBankAccount()
    {
        var act = () => Create(BankTransactionType.TransferOut, transferGroupId: Guid.NewGuid());

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BANK_TRANSACTION_TRANSFER_COUNTERPART_REQUIRED");
    }

    [Theory]
    [InlineData(BankTransactionType.Deposit, true)]
    [InlineData(BankTransactionType.TransferIn, true)]
    [InlineData(BankTransactionType.Interest, true)]
    [InlineData(BankTransactionType.Withdrawal, false)]
    [InlineData(BankTransactionType.TransferOut, false)]
    [InlineData(BankTransactionType.Fee, false)]
    public void Create_Should_ResolveIsIncrease_FromType(BankTransactionType type, bool expectedIsIncrease)
    {
        var counterpartBankAccountId = type is BankTransactionType.TransferOut or BankTransactionType.TransferIn ? Guid.NewGuid() : (Guid?)null;
        var transferGroupId = type is BankTransactionType.TransferOut or BankTransactionType.TransferIn ? Guid.NewGuid() : (Guid?)null;

        var transaction = Create(type, amount: 250m, counterpartBankAccountId: counterpartBankAccountId, transferGroupId: transferGroupId);

        transaction.IsIncrease.Should().Be(expectedIsIncrease);
        transaction.SignedAmount.Should().Be(expectedIsIncrease ? 250m : -250m);
        transaction.Status.Should().Be(BankTransactionStatus.Draft);
    }

    [Fact]
    public void Submit_Should_TransitionToPendingApproval()
    {
        var transaction = Create(BankTransactionType.Deposit);

        transaction.Submit(ActorId);

        transaction.Status.Should().Be(BankTransactionStatus.PendingApproval);
    }

    [Fact]
    public void Submit_Should_Throw_When_NotDraft()
    {
        var transaction = Create(BankTransactionType.Deposit);
        transaction.Submit(ActorId);

        var act = () => transaction.Submit(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BANK_TRANSACTION_INVALID_TRANSITION");
    }

    [Fact]
    public void Post_Should_TransitionFromDraft_ToPosted_ForTransferPath()
    {
        var transaction = Create(BankTransactionType.Deposit);
        var voucherId = Guid.NewGuid();

        transaction.Post(voucherId, ActorId);

        transaction.Status.Should().Be(BankTransactionStatus.Posted);
        transaction.VoucherId.Should().Be(voucherId);
    }

    [Fact]
    public void Post_Should_TransitionFromPendingApproval_ToPosted()
    {
        var transaction = Create(BankTransactionType.Deposit);
        transaction.Submit(ActorId);
        transaction.AttachWorkflowInstance(Guid.NewGuid(), ActorId);

        transaction.Post(Guid.NewGuid(), ActorId);

        transaction.Status.Should().Be(BankTransactionStatus.Posted);
    }

    [Fact]
    public void Reject_Should_TransitionToRejected_And_SetReason()
    {
        var transaction = Create(BankTransactionType.Deposit);
        transaction.Submit(ActorId);

        transaction.Reject("Not needed.", ActorId);

        transaction.Status.Should().Be(BankTransactionStatus.Rejected);
        transaction.RejectionReason.Should().Be("Not needed.");
    }

    [Fact]
    public void CreateReversal_Should_Throw_When_NotPosted()
    {
        var transaction = Create(BankTransactionType.Deposit);

        var act = () => transaction.CreateReversal(FiscalPeriodId, TransactionDate, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BANK_TRANSACTION_INVALID_TRANSITION");
    }

    [Fact]
    public void CreateReversal_Should_FlipIsIncrease_And_PrefixTransactionNumber()
    {
        var transaction = Create(BankTransactionType.Deposit, "BT-0001");
        transaction.Post(Guid.NewGuid(), ActorId);

        var reversal = transaction.CreateReversal(FiscalPeriodId, TransactionDate, ActorId);

        reversal.TransactionNumber.Should().Be("REV-BT-0001");
        reversal.IsIncrease.Should().BeFalse();
        reversal.SourceReferenceType.Should().Be("Finance.BankTransaction");
        reversal.SourceReferenceId.Should().Be(transaction.Id);
        reversal.Status.Should().Be(BankTransactionStatus.Draft);
    }

    [Fact]
    public void MarkReversed_Should_SetStatusReversed()
    {
        var transaction = Create(BankTransactionType.Deposit);
        transaction.Post(Guid.NewGuid(), ActorId);
        var reversal = transaction.CreateReversal(FiscalPeriodId, TransactionDate, ActorId);

        transaction.MarkReversed(reversal.Id, ActorId);

        transaction.Status.Should().Be(BankTransactionStatus.Reversed);
    }

    [Fact]
    public void MarkReconciled_Should_SetBankStatementLineId()
    {
        var transaction = Create(BankTransactionType.Deposit);
        transaction.Post(Guid.NewGuid(), ActorId);
        var lineId = Guid.NewGuid();

        transaction.MarkReconciled(lineId, ActorId);

        transaction.BankStatementLineId.Should().Be(lineId);
    }

    [Fact]
    public void MarkReconciled_Should_Throw_When_NotPosted()
    {
        var transaction = Create(BankTransactionType.Deposit);

        var act = () => transaction.MarkReconciled(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BANK_TRANSACTION_INVALID_TRANSITION");
    }
}
