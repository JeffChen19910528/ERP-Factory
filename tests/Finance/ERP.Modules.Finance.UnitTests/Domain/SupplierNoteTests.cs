using ERP.Modules.Finance.Domain.AccountsPayable;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class SupplierNoteTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SupplierInvoiceId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly PostingDate = new(2026, 1, 20);

    private static SupplierNoteLineInput Line(decimal amount) => new(Guid.NewGuid(), amount, null);

    private static SupplierNote CreateNote(SupplierNoteType noteType = SupplierNoteType.Credit, string noteNumber = "CN-0001") =>
        SupplierNote.Create(TenantId, CompanyId, noteNumber, noteType, SupplierInvoiceId, FiscalPeriodId, PostingDate, "Test", [Line(30)], ActorId);

    [Fact]
    public void Create_Should_Throw_When_NoLines()
    {
        var act = () => SupplierNote.Create(
            TenantId, CompanyId, "CN-0001", SupplierNoteType.Credit, SupplierInvoiceId, FiscalPeriodId, PostingDate, "Test", [], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_NOTE_MINIMUM_LINES");
    }

    [Theory]
    [InlineData(SupplierNoteType.Credit)]
    [InlineData(SupplierNoteType.Debit)]
    public void Create_Should_Succeed_And_ComputeTotalAmount(SupplierNoteType noteType)
    {
        var note = CreateNote(noteType);

        note.Status.Should().Be(SupplierNoteStatus.Draft);
        note.NoteType.Should().Be(noteType);
        note.TotalAmount.Should().Be(30);
    }

    [Fact]
    public void Submit_Should_TransitionToPendingApproval()
    {
        var note = CreateNote();

        note.Submit(ActorId);

        note.Status.Should().Be(SupplierNoteStatus.PendingApproval);
    }

    [Fact]
    public void Approve_Should_SetVoucherId()
    {
        var note = CreateNote();
        note.Submit(ActorId);
        var voucherId = Guid.NewGuid();

        note.Approve(voucherId, ActorId);

        note.Status.Should().Be(SupplierNoteStatus.Approved);
        note.VoucherId.Should().Be(voucherId);
    }

    [Fact]
    public void Approve_Should_Throw_When_NotPendingApproval()
    {
        var note = CreateNote();

        var act = () => note.Approve(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_NOTE_INVALID_TRANSITION");
    }

    [Fact]
    public void Reject_Should_SetReason()
    {
        var note = CreateNote();
        note.Submit(ActorId);

        note.Reject("Not applicable.", ActorId);

        note.Status.Should().Be(SupplierNoteStatus.Rejected);
        note.RejectionReason.Should().Be("Not applicable.");
    }

    [Fact]
    public void Reject_Should_Throw_When_NotPendingApproval()
    {
        var note = CreateNote();

        var act = () => note.Reject("Reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_NOTE_INVALID_TRANSITION");
    }
}
