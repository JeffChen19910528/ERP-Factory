using ERP.Modules.Finance.Domain.FiscalYears;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class FiscalYearTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public void Open_Should_GenerateEvenlySpacedPeriods_SpanningFullYear_NoGapsOrOverlaps()
    {
        var start = new DateOnly(2026, 1, 1);
        var end = new DateOnly(2027, 1, 1);

        var fiscalYear = FiscalYear.Open(TenantId, CompanyId, "FY2026", start, end, 12, ActorId);

        fiscalYear.Periods.Should().HaveCount(12);
        fiscalYear.Periods.Should().OnlyContain(p => p.Status == FiscalPeriodStatus.Open);
        fiscalYear.Periods.OrderBy(p => p.PeriodNumber).First().StartDate.Should().Be(start);
        fiscalYear.Periods.OrderBy(p => p.PeriodNumber).Last().EndDate.Should().Be(end);

        var ordered = fiscalYear.Periods.OrderBy(p => p.PeriodNumber).ToList();
        for (var i = 1; i < ordered.Count; i++)
        {
            ordered[i].StartDate.Should().Be(ordered[i - 1].EndDate);
        }
    }

    [Fact]
    public void Open_Should_Throw_When_EndDateNotAfterStartDate()
    {
        var act = () => FiscalYear.Open(TenantId, CompanyId, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 1), 12, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FISCAL_YEAR_DATE_RANGE_INVALID");
    }

    [Fact]
    public void Open_Should_Throw_When_CodeMissing()
    {
        var act = () => FiscalYear.Open(TenantId, CompanyId, "", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "FISCAL_YEAR_CODE_REQUIRED");
    }

    private static FiscalYear CreateOpenYear() =>
        FiscalYear.Open(TenantId, CompanyId, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 4, ActorId);

    [Fact]
    public void CloseLockReopen_Should_TransitionPeriodStatus()
    {
        var fiscalYear = CreateOpenYear();
        var period = fiscalYear.Periods.First();

        fiscalYear.LockFiscalPeriod(period.Id, ActorId);
        period.Status.Should().Be(FiscalPeriodStatus.Locked);

        fiscalYear.CloseFiscalPeriod(period.Id, ActorId);
        period.Status.Should().Be(FiscalPeriodStatus.Closed);

        fiscalYear.ReopenFiscalPeriod(period.Id, ActorId);
        period.Status.Should().Be(FiscalPeriodStatus.Open);
    }

    [Fact]
    public void Close_Should_Throw_When_AlreadyClosed()
    {
        var fiscalYear = CreateOpenYear();
        var period = fiscalYear.Periods.First();
        fiscalYear.CloseFiscalPeriod(period.Id, ActorId);

        var act = () => fiscalYear.CloseFiscalPeriod(period.Id, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FISCAL_PERIOD_INVALID_TRANSITION");
    }

    [Fact]
    public void PrepareClosing_Should_Throw_When_AnyPeriodStillOpen()
    {
        var fiscalYear = CreateOpenYear();

        var act = () => fiscalYear.PrepareClosing(hasDraftEntries: false, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FISCAL_YEAR_HAS_OPEN_PERIODS");
    }

    [Fact]
    public void PrepareClosing_Should_Throw_When_DraftEntriesExist()
    {
        var fiscalYear = CreateOpenYear();
        foreach (var period in fiscalYear.Periods)
        {
            fiscalYear.CloseFiscalPeriod(period.Id, ActorId);
        }

        var act = () => fiscalYear.PrepareClosing(hasDraftEntries: true, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FISCAL_YEAR_HAS_DRAFT_ENTRIES");
    }

    [Fact]
    public void PrepareClosing_Should_Succeed_When_AllPeriodsClosedAndNoDraftEntries()
    {
        var fiscalYear = CreateOpenYear();
        foreach (var period in fiscalYear.Periods)
        {
            fiscalYear.CloseFiscalPeriod(period.Id, ActorId);
        }

        fiscalYear.PrepareClosing(hasDraftEntries: false, ActorId);

        fiscalYear.Status.Should().Be(FiscalYearStatus.PendingClose);
    }

    // ---------- CompleteYearEndClosing (Financial Closing sprint) ----------

    private static FiscalYear CreatePendingCloseYear()
    {
        var fiscalYear = CreateOpenYear();
        foreach (var period in fiscalYear.Periods)
        {
            fiscalYear.CloseFiscalPeriod(period.Id, ActorId);
        }

        fiscalYear.PrepareClosing(hasDraftEntries: false, ActorId);
        return fiscalYear;
    }

    [Fact]
    public void CompleteYearEndClosing_Should_Transition_PendingCloseToClosed()
    {
        var fiscalYear = CreatePendingCloseYear();

        fiscalYear.CompleteYearEndClosing(ActorId);

        fiscalYear.Status.Should().Be(FiscalYearStatus.Closed);
    }

    [Fact]
    public void CompleteYearEndClosing_Should_Throw_When_NotPendingClose()
    {
        var fiscalYear = CreateOpenYear();

        var act = () => fiscalYear.CompleteYearEndClosing(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FISCAL_YEAR_NOT_PENDING_CLOSE");
    }

    [Fact]
    public void CompleteYearEndClosing_Should_Throw_When_AlreadyClosed()
    {
        var fiscalYear = CreatePendingCloseYear();
        fiscalYear.CompleteYearEndClosing(ActorId);

        var act = () => fiscalYear.CompleteYearEndClosing(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FISCAL_YEAR_NOT_PENDING_CLOSE");
    }

    // ---------- ReopenYear (Financial Closing sprint, Business Rule 7) ----------

    [Fact]
    public void ReopenYear_Should_Transition_ClosedToOpen_And_LeavePeriodsUntouched()
    {
        var fiscalYear = CreatePendingCloseYear();
        fiscalYear.CompleteYearEndClosing(ActorId);

        fiscalYear.ReopenYear(ActorId);

        fiscalYear.Status.Should().Be(FiscalYearStatus.Open);
        fiscalYear.Periods.Should().OnlyContain(p => p.Status == FiscalPeriodStatus.Closed, "Business Rule 7: ReopenYear must never reopen Periods.");
    }

    [Fact]
    public void ReopenYear_Should_Transition_PendingCloseToOpen_And_LeavePeriodsUntouched()
    {
        var fiscalYear = CreatePendingCloseYear();

        fiscalYear.ReopenYear(ActorId);

        fiscalYear.Status.Should().Be(FiscalYearStatus.Open);
        fiscalYear.Periods.Should().OnlyContain(p => p.Status == FiscalPeriodStatus.Closed);
    }

    [Fact]
    public void ReopenYear_Should_Throw_When_StillFullyOpen()
    {
        var fiscalYear = CreateOpenYear();

        var act = () => fiscalYear.ReopenYear(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "FISCAL_YEAR_NOT_CLOSED_FOR_REOPENING");
    }
}
