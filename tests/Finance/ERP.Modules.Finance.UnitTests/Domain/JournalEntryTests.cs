using ERP.Modules.Finance.Domain.JournalEntries;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class JournalEntryTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly PostingDate = new(2026, 1, 15);

    private static JournalEntryLineInput Line(decimal debit, decimal credit) =>
        new(Guid.NewGuid(), debit, credit, null, null);

    [Fact]
    public void Create_Should_Throw_When_FewerThanTwoLines()
    {
        var act = () => JournalEntry.Create(
            TenantId, CompanyId, FiscalPeriodId, PostingDate, "Test", null, null, [Line(100, 0)], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "JOURNAL_ENTRY_MINIMUM_LINES");
    }

    [Fact]
    public void Create_Should_Throw_When_NotBalanced()
    {
        var act = () => JournalEntry.Create(
            TenantId, CompanyId, FiscalPeriodId, PostingDate, "Test", null, null, [Line(100, 0), Line(0, 90)], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "JOURNAL_ENTRY_NOT_BALANCED");
    }

    [Fact]
    public void Create_Should_Throw_When_LineIsBothDebitAndCredit()
    {
        var accountId = Guid.NewGuid();
        var lines = new List<JournalEntryLineInput> { new(accountId, 100, 50, null, null), Line(0, 50) };

        var act = () => JournalEntry.Create(TenantId, CompanyId, FiscalPeriodId, PostingDate, "Test", null, null, lines, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "JOURNAL_LINE_MUST_BE_DEBIT_OR_CREDIT");
    }

    [Fact]
    public void Create_Should_Succeed_When_Balanced()
    {
        var entry = JournalEntry.Create(
            TenantId, CompanyId, FiscalPeriodId, PostingDate, "Test", "Inventory.InventoryTransaction", Guid.NewGuid(),
            [Line(100, 0), Line(0, 100)], ActorId);

        entry.Status.Should().Be(JournalEntryStatus.Draft);
        entry.TotalDebit.Should().Be(100);
        entry.TotalCredit.Should().Be(100);
        entry.Lines.Should().HaveCount(2);
    }

    [Fact]
    public void Create_Should_DefaultJournalType_ToGeneral_When_Omitted()
    {
        var entry = JournalEntry.Create(
            TenantId, CompanyId, FiscalPeriodId, PostingDate, "Test", null, null, [Line(100, 0), Line(0, 100)], ActorId);

        entry.JournalType.Should().Be(JournalEntryType.General);
    }

    [Theory]
    [InlineData(JournalEntryType.General)]
    [InlineData(JournalEntryType.Adjustment)]
    [InlineData(JournalEntryType.Opening)]
    [InlineData(JournalEntryType.Closing)]
    public void Create_Should_Accept_NonReservedJournalTypes(JournalEntryType journalType)
    {
        var entry = JournalEntry.Create(
            TenantId, CompanyId, FiscalPeriodId, PostingDate, "Test", null, null, [Line(100, 0), Line(0, 100)], ActorId, journalType);

        entry.JournalType.Should().Be(journalType);
    }

    [Fact]
    public void Create_Should_Throw_When_JournalTypeIsReversal()
    {
        var act = () => JournalEntry.Create(
            TenantId, CompanyId, FiscalPeriodId, PostingDate, "Test", null, null, [Line(100, 0), Line(0, 100)], ActorId,
            JournalEntryType.Reversal);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "JOURNAL_ENTRY_TYPE_REVERSAL_RESERVED");
    }

    private static JournalEntry CreateBalancedDraft() =>
        JournalEntry.Create(TenantId, CompanyId, FiscalPeriodId, PostingDate, "Test", null, null, [Line(100, 0), Line(0, 100)], ActorId);

    [Fact]
    public void Post_Should_TransitionToPosted()
    {
        var entry = CreateBalancedDraft();

        entry.Post(ActorId);

        entry.Status.Should().Be(JournalEntryStatus.Posted);
    }

    [Fact]
    public void Post_Should_Throw_When_NotDraft()
    {
        var entry = CreateBalancedDraft();
        entry.Post(ActorId);

        var act = () => entry.Post(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "JOURNAL_ENTRY_INVALID_TRANSITION");
    }

    [Fact]
    public void CreateReversal_Should_Throw_When_NotPosted()
    {
        var entry = CreateBalancedDraft();

        var act = () => entry.CreateReversal(FiscalPeriodId, PostingDate, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "JOURNAL_ENTRY_INVALID_TRANSITION");
    }

    [Fact]
    public void CreateReversal_Should_SwapEveryLinesDebitAndCredit()
    {
        var entry = CreateBalancedDraft();
        entry.Post(ActorId);

        var reversal = entry.CreateReversal(FiscalPeriodId, PostingDate, ActorId);

        reversal.SourceReferenceType.Should().Be("Finance.JournalEntry");
        reversal.SourceReferenceId.Should().Be(entry.Id);
        reversal.Lines.Should().HaveCount(2);

        var originalLines = entry.Lines.OrderBy(l => l.DebitAmount).ToList();
        var reversalLines = reversal.Lines.OrderBy(l => l.CreditAmount).ToList();

        reversal.Lines.Should().Contain(l => l.DebitAmount == 100 && l.CreditAmount == 0);
        reversal.Lines.Should().Contain(l => l.DebitAmount == 0 && l.CreditAmount == 100);
    }

    [Theory]
    [InlineData(JournalEntryType.General)]
    [InlineData(JournalEntryType.Adjustment)]
    [InlineData(JournalEntryType.Opening)]
    [InlineData(JournalEntryType.Closing)]
    public void CreateReversal_Should_AlwaysProduce_ReversalJournalType(JournalEntryType originalJournalType)
    {
        var entry = JournalEntry.Create(
            TenantId, CompanyId, FiscalPeriodId, PostingDate, "Test", null, null, [Line(100, 0), Line(0, 100)], ActorId,
            originalJournalType);
        entry.Post(ActorId);

        var reversal = entry.CreateReversal(FiscalPeriodId, PostingDate, ActorId);

        reversal.JournalType.Should().Be(JournalEntryType.Reversal);
        entry.JournalType.Should().Be(originalJournalType);
    }

    [Fact]
    public void MarkReversed_Should_SetStatusReversed()
    {
        var entry = CreateBalancedDraft();
        entry.Post(ActorId);
        var reversal = entry.CreateReversal(FiscalPeriodId, PostingDate, ActorId);

        entry.MarkReversed(reversal.Id, ActorId);

        entry.Status.Should().Be(JournalEntryStatus.Reversed);
    }

    [Fact]
    public void MarkReversed_Should_Throw_When_NotPosted()
    {
        var entry = CreateBalancedDraft();

        var act = () => entry.MarkReversed(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "JOURNAL_ENTRY_INVALID_TRANSITION");
    }
}
