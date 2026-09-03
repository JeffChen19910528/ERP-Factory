using ERP.Modules.Finance.Domain.Vouchers;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class VoucherTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly PostingDate = new(2026, 1, 15);

    private static VoucherLineInput Line(decimal debit, decimal credit) =>
        new(Guid.NewGuid(), debit, credit, null, null);

    private static Voucher CreateVoucher(string voucherNumber = "PV-0001", VoucherType voucherType = VoucherType.Payment) =>
        Voucher.Create(TenantId, CompanyId, voucherNumber, voucherType, FiscalPeriodId, PostingDate, "Test", [Line(100, 0), Line(0, 100)], ActorId);

    [Fact]
    public void Create_Should_Throw_When_FewerThanTwoLines()
    {
        var act = () => Voucher.Create(TenantId, CompanyId, "PV-0001", VoucherType.Payment, FiscalPeriodId, PostingDate, "Test", [Line(100, 0)], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "VOUCHER_MINIMUM_LINES");
    }

    [Fact]
    public void Create_Should_Throw_When_NotBalanced()
    {
        var act = () => Voucher.Create(
            TenantId, CompanyId, "PV-0001", VoucherType.Payment, FiscalPeriodId, PostingDate, "Test", [Line(100, 0), Line(0, 90)], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "VOUCHER_NOT_BALANCED");
    }

    [Fact]
    public void Create_Should_Throw_When_VoucherNumberMissing()
    {
        var act = () => Voucher.Create(
            TenantId, CompanyId, "  ", VoucherType.Payment, FiscalPeriodId, PostingDate, "Test", [Line(100, 0), Line(0, 100)], ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "VOUCHER_NUMBER_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_LineIsBothDebitAndCredit()
    {
        var accountId = Guid.NewGuid();
        var lines = new List<VoucherLineInput> { new(accountId, 100, 50, null, null), Line(0, 50) };

        var act = () => Voucher.Create(TenantId, CompanyId, "PV-0001", VoucherType.Payment, FiscalPeriodId, PostingDate, "Test", lines, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "VOUCHER_LINE_MUST_BE_DEBIT_OR_CREDIT");
    }

    [Fact]
    public void Create_Should_Succeed_When_Balanced()
    {
        var voucher = CreateVoucher();

        voucher.Status.Should().Be(VoucherStatus.Draft);
        voucher.TotalDebit.Should().Be(100);
        voucher.TotalCredit.Should().Be(100);
        voucher.Lines.Should().HaveCount(2);
    }

    [Fact]
    public void Submit_Should_TransitionToPendingApproval()
    {
        var voucher = CreateVoucher();

        voucher.Submit(ActorId);

        voucher.Status.Should().Be(VoucherStatus.PendingApproval);
    }

    [Fact]
    public void Submit_Should_Throw_When_NotDraft()
    {
        var voucher = CreateVoucher();
        voucher.Submit(ActorId);

        var act = () => voucher.Submit(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "VOUCHER_INVALID_TRANSITION");
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_NotPendingApproval()
    {
        var voucher = CreateVoucher();

        var act = () => voucher.AttachWorkflowInstance(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "VOUCHER_INVALID_TRANSITION");
    }

    [Fact]
    public void AttachWorkflowInstance_Should_SetWorkflowInstanceId()
    {
        var voucher = CreateVoucher();
        voucher.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();

        voucher.AttachWorkflowInstance(workflowInstanceId, ActorId);

        voucher.WorkflowInstanceId.Should().Be(workflowInstanceId);
    }

    [Fact]
    public void Post_Should_TransitionFromPendingApproval_ToPosted()
    {
        var voucher = CreateVoucher();
        voucher.Submit(ActorId);
        voucher.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        var journalEntryId = Guid.NewGuid();

        voucher.Post(journalEntryId, ActorId);

        voucher.Status.Should().Be(VoucherStatus.Posted);
        voucher.JournalEntryId.Should().Be(journalEntryId);
    }

    [Fact]
    public void Post_Should_TransitionFromDraft_ToPosted_ForReversalPath()
    {
        var voucher = CreateVoucher();

        voucher.Post(Guid.NewGuid(), ActorId);

        voucher.Status.Should().Be(VoucherStatus.Posted);
    }

    [Fact]
    public void Post_Should_Throw_When_AlreadyPosted()
    {
        var voucher = CreateVoucher();
        voucher.Post(Guid.NewGuid(), ActorId);

        var act = () => voucher.Post(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "VOUCHER_INVALID_TRANSITION");
    }

    [Fact]
    public void Reject_Should_TransitionToRejected_And_SetReason()
    {
        var voucher = CreateVoucher();
        voucher.Submit(ActorId);

        voucher.Reject("Insufficient documentation.", ActorId);

        voucher.Status.Should().Be(VoucherStatus.Rejected);
        voucher.RejectionReason.Should().Be("Insufficient documentation.");
    }

    [Fact]
    public void Reject_Should_Throw_When_NotPendingApproval()
    {
        var voucher = CreateVoucher();

        var act = () => voucher.Reject("Reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "VOUCHER_INVALID_TRANSITION");
    }

    [Fact]
    public void CreateReversal_Should_Throw_When_NotPosted()
    {
        var voucher = CreateVoucher();

        var act = () => voucher.CreateReversal(FiscalPeriodId, PostingDate, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "VOUCHER_INVALID_TRANSITION");
    }

    [Fact]
    public void CreateReversal_Should_SwapEveryLinesDebitAndCredit_And_PrefixVoucherNumber()
    {
        var voucher = CreateVoucher("PV-0001");
        voucher.Post(Guid.NewGuid(), ActorId);

        var reversal = voucher.CreateReversal(FiscalPeriodId, PostingDate, ActorId);

        reversal.VoucherNumber.Should().Be("REV-PV-0001");
        reversal.SourceReferenceType.Should().Be("Finance.Voucher");
        reversal.SourceReferenceId.Should().Be(voucher.Id);
        reversal.Status.Should().Be(VoucherStatus.Draft);
        reversal.Lines.Should().Contain(l => l.DebitAmount == 100 && l.CreditAmount == 0);
        reversal.Lines.Should().Contain(l => l.DebitAmount == 0 && l.CreditAmount == 100);
    }

    [Fact]
    public void MarkReversed_Should_SetStatusReversed()
    {
        var voucher = CreateVoucher();
        voucher.Post(Guid.NewGuid(), ActorId);
        var reversal = voucher.CreateReversal(FiscalPeriodId, PostingDate, ActorId);

        voucher.MarkReversed(reversal.Id, ActorId);

        voucher.Status.Should().Be(VoucherStatus.Reversed);
    }

    [Fact]
    public void MarkReversed_Should_Throw_When_NotPosted()
    {
        var voucher = CreateVoucher();

        var act = () => voucher.MarkReversed(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "VOUCHER_INVALID_TRANSITION");
    }
}
