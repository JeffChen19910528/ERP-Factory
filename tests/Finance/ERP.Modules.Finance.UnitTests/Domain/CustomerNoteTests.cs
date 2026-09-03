using ERP.Modules.Finance.Domain.AccountsReceivable;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class CustomerNoteTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CustomerInvoiceId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly PostingDate = new(2026, 1, 20);

    private static CustomerNoteLineInput Line(decimal amount) => new(Guid.NewGuid(), amount, null);

    private static CustomerNote CreateNote(CustomerNoteType noteType = CustomerNoteType.Credit, string noteNumber = "CCN-0001") =>
        CustomerNote.Create(TenantId, CompanyId, noteNumber, noteType, CustomerInvoiceId, FiscalPeriodId, PostingDate, "Test", [Line(30)], ActorId);

    [Fact]
    public void Create_Should_Throw_When_NoLines()
    {
        var act = () => CustomerNote.Create(
            TenantId, CompanyId, "CCN-0001", CustomerNoteType.Credit, CustomerInvoiceId, FiscalPeriodId, PostingDate, "Test", [], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_NOTE_MINIMUM_LINES");
    }

    [Theory]
    [InlineData(CustomerNoteType.Credit)]
    [InlineData(CustomerNoteType.Debit)]
    public void Create_Should_Succeed_And_ComputeTotalAmount(CustomerNoteType noteType)
    {
        var note = CreateNote(noteType);

        note.Status.Should().Be(CustomerNoteStatus.Draft);
        note.NoteType.Should().Be(noteType);
        note.TotalAmount.Should().Be(30);
    }

    [Fact]
    public void Submit_Should_TransitionToPendingApproval()
    {
        var note = CreateNote();

        note.Submit(ActorId);

        note.Status.Should().Be(CustomerNoteStatus.PendingApproval);
    }

    [Fact]
    public void Approve_Should_SetVoucherId()
    {
        var note = CreateNote();
        note.Submit(ActorId);
        var voucherId = Guid.NewGuid();

        note.Approve(voucherId, ActorId);

        note.Status.Should().Be(CustomerNoteStatus.Approved);
        note.VoucherId.Should().Be(voucherId);
    }

    [Fact]
    public void Approve_Should_Throw_When_NotPendingApproval()
    {
        var note = CreateNote();

        var act = () => note.Approve(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_NOTE_INVALID_TRANSITION");
    }

    [Fact]
    public void Reject_Should_SetReason()
    {
        var note = CreateNote();
        note.Submit(ActorId);

        note.Reject("Not applicable.", ActorId);

        note.Status.Should().Be(CustomerNoteStatus.Rejected);
        note.RejectionReason.Should().Be("Not applicable.");
    }

    [Fact]
    public void Reject_Should_Throw_When_NotPendingApproval()
    {
        var note = CreateNote();

        var act = () => note.Reject("Reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_NOTE_INVALID_TRANSITION");
    }
}
