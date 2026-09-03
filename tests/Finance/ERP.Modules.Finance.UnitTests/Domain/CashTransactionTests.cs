using ERP.Modules.Finance.Domain.Cash;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class CashTransactionTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CashAccountId = Guid.NewGuid();
    private static readonly Guid CounterpartAccountId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly TransactionDate = new(2026, 1, 15);

    private static CashTransaction CreateReceipt(string number = "CR-0001", decimal amount = 100m) =>
        CashTransaction.Create(
            TenantId, CompanyId, number, CashAccountId, CashTransactionType.Receipt, amount, TransactionDate, FiscalPeriodId, "Test",
            CounterpartAccountId, counterpartCashAccountId: null, transferGroupId: null, sourceReferenceType: null, sourceReferenceId: null,
            isIncrease: true, ActorId);

    private static CashTransaction CreatePayment(string number = "CP-0001", decimal amount = 100m) =>
        CashTransaction.Create(
            TenantId, CompanyId, number, CashAccountId, CashTransactionType.Payment, amount, TransactionDate, FiscalPeriodId, "Test",
            CounterpartAccountId, counterpartCashAccountId: null, transferGroupId: null, sourceReferenceType: null, sourceReferenceId: null,
            isIncrease: false, ActorId);

    [Fact]
    public void Create_Should_Throw_When_AmountNotPositive()
    {
        var act = () => CreateReceipt(amount: 0m);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CASH_TRANSACTION_AMOUNT_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_TransactionNumberMissing()
    {
        var act = () => CreateReceipt(number: "  ");

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CASH_TRANSACTION_NUMBER_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_TransferMissingCounterpartCashAccount()
    {
        var act = () => CashTransaction.Create(
            TenantId, CompanyId, "TR-0001", CashAccountId, CashTransactionType.TransferOut, 100m, TransactionDate, FiscalPeriodId, "Test",
            CounterpartAccountId, counterpartCashAccountId: null, transferGroupId: Guid.NewGuid(), sourceReferenceType: null,
            sourceReferenceId: null, isIncrease: false, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CASH_TRANSACTION_TRANSFER_COUNTERPART_REQUIRED");
    }

    [Fact]
    public void Create_Receipt_Should_Default_ToIncrease_And_PositiveSignedAmount()
    {
        var transaction = CreateReceipt(amount: 250m);

        transaction.IsIncrease.Should().BeTrue();
        transaction.SignedAmount.Should().Be(250m);
        transaction.Status.Should().Be(CashTransactionStatus.Draft);
    }

    [Fact]
    public void Create_Payment_Should_Default_ToDecrease_And_NegativeSignedAmount()
    {
        var transaction = CreatePayment(amount: 250m);

        transaction.IsIncrease.Should().BeFalse();
        transaction.SignedAmount.Should().Be(-250m);
    }

    [Fact]
    public void Submit_Should_TransitionToPendingApproval()
    {
        var transaction = CreateReceipt();

        transaction.Submit(ActorId);

        transaction.Status.Should().Be(CashTransactionStatus.PendingApproval);
    }

    [Fact]
    public void Submit_Should_Throw_When_NotDraft()
    {
        var transaction = CreateReceipt();
        transaction.Submit(ActorId);

        var act = () => transaction.Submit(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CASH_TRANSACTION_INVALID_TRANSITION");
    }

    [Fact]
    public void Post_Should_TransitionFromDraft_ToPosted_ForSystemGeneratedPath()
    {
        var transaction = CreateReceipt();
        var voucherId = Guid.NewGuid();

        transaction.Post(voucherId, ActorId);

        transaction.Status.Should().Be(CashTransactionStatus.Posted);
        transaction.VoucherId.Should().Be(voucherId);
    }

    [Fact]
    public void Post_Should_TransitionFromPendingApproval_ToPosted()
    {
        var transaction = CreateReceipt();
        transaction.Submit(ActorId);
        transaction.AttachWorkflowInstance(Guid.NewGuid(), ActorId);

        transaction.Post(Guid.NewGuid(), ActorId);

        transaction.Status.Should().Be(CashTransactionStatus.Posted);
    }

    [Fact]
    public void Post_Should_Throw_When_AlreadyPosted()
    {
        var transaction = CreateReceipt();
        transaction.Post(Guid.NewGuid(), ActorId);

        var act = () => transaction.Post(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CASH_TRANSACTION_INVALID_TRANSITION");
    }

    [Fact]
    public void Reject_Should_TransitionToRejected_And_SetReason()
    {
        var transaction = CreateReceipt();
        transaction.Submit(ActorId);

        transaction.Reject("Not needed.", ActorId);

        transaction.Status.Should().Be(CashTransactionStatus.Rejected);
        transaction.RejectionReason.Should().Be("Not needed.");
    }

    [Fact]
    public void CreateReversal_Should_Throw_When_NotPosted()
    {
        var transaction = CreateReceipt();

        var act = () => transaction.CreateReversal(FiscalPeriodId, TransactionDate, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CASH_TRANSACTION_INVALID_TRANSITION");
    }

    [Fact]
    public void CreateReversal_Should_FlipIsIncrease_And_PrefixTransactionNumber()
    {
        var transaction = CreateReceipt("CR-0001");
        transaction.Post(Guid.NewGuid(), ActorId);

        var reversal = transaction.CreateReversal(FiscalPeriodId, TransactionDate, ActorId);

        reversal.TransactionNumber.Should().Be("REV-CR-0001");
        reversal.IsIncrease.Should().BeFalse();
        reversal.SourceReferenceType.Should().Be("Finance.CashTransaction");
        reversal.SourceReferenceId.Should().Be(transaction.Id);
        reversal.Status.Should().Be(CashTransactionStatus.Draft);
    }

    [Fact]
    public void MarkReversed_Should_SetStatusReversed()
    {
        var transaction = CreateReceipt();
        transaction.Post(Guid.NewGuid(), ActorId);
        var reversal = transaction.CreateReversal(FiscalPeriodId, TransactionDate, ActorId);

        transaction.MarkReversed(reversal.Id, ActorId);

        transaction.Status.Should().Be(CashTransactionStatus.Reversed);
    }

    [Fact]
    public void MarkReconciled_Should_SetCashReconciliationId()
    {
        var transaction = CreateReceipt();
        transaction.Post(Guid.NewGuid(), ActorId);
        var reconciliationId = Guid.NewGuid();

        transaction.MarkReconciled(reconciliationId, ActorId);

        transaction.CashReconciliationId.Should().Be(reconciliationId);
    }

    [Fact]
    public void MarkReconciled_Should_Throw_When_NotPosted()
    {
        var transaction = CreateReceipt();

        var act = () => transaction.MarkReconciled(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CASH_TRANSACTION_INVALID_TRANSITION");
    }
}
