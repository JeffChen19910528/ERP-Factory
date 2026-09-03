using ERP.Modules.Finance.Domain.JournalEntries;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.JournalEntries;

public class JournalEntryRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly JournalEntryRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly PostingDate = new(2026, 1, 15);

    public JournalEntryRepositoryTests() => _repository = new JournalEntryRepository(_factory.Context);

    private static JournalEntryLineInput Line(decimal debit, decimal credit) => new(Guid.NewGuid(), debit, credit, null, null);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip_WithLines()
    {
        var entry = JournalEntry.Create(
            TenantId, CompanyId, FiscalPeriodId, PostingDate, "Test Entry", null, null, [Line(100, 0), Line(0, 100)], ActorId);
        _repository.Add(entry);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(entry.Id);

        loaded.Should().NotBeNull();
        loaded!.Lines.Should().HaveCount(2);
        loaded.TotalDebit.Should().Be(100);
        loaded.TotalCredit.Should().Be(100);
        loaded.Status.Should().Be(JournalEntryStatus.Draft);
    }

    [Fact]
    public async Task HasDraftEntryForPeriodsAsync_Should_DetectDraftEntries()
    {
        var entry = JournalEntry.Create(
            TenantId, CompanyId, FiscalPeriodId, PostingDate, "Test Entry", null, null, [Line(100, 0), Line(0, 100)], ActorId);
        _repository.Add(entry);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var hasDrafts = await _repository.HasDraftEntryForPeriodsAsync(CompanyId, [FiscalPeriodId]);
        hasDrafts.Should().BeTrue();

        var hasDraftsElsewhere = await _repository.HasDraftEntryForPeriodsAsync(CompanyId, [Guid.NewGuid()]);
        hasDraftsElsewhere.Should().BeFalse();
    }

    [Fact]
    public async Task HasDraftEntryForPeriodsAsync_Should_ExcludePostedEntries()
    {
        var entry = JournalEntry.Create(
            TenantId, CompanyId, FiscalPeriodId, PostingDate, "Test Entry", null, null, [Line(100, 0), Line(0, 100)], ActorId);
        entry.Post(ActorId);
        _repository.Add(entry);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var hasDrafts = await _repository.HasDraftEntryForPeriodsAsync(CompanyId, [FiscalPeriodId]);

        hasDrafts.Should().BeFalse();
    }

    public void Dispose() => _factory.Dispose();
}
