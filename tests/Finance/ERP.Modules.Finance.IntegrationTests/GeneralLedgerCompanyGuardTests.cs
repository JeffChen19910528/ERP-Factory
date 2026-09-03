using ERP.Modules.Finance.Application.FiscalYears.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.Modules.Finance.Application.PostingRules.Services;
using ERP.Modules.Finance.Domain.FiscalYears;
using ERP.Modules.Finance.Domain.JournalEntries;
using ERP.Modules.Finance.Domain.PostingRules;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests;

/// <summary>Cross-company isolation across all five General Ledger aggregates (docs/specifications/usecases/
/// finance/GeneralLedger.md's own Integration Test list) - mirrors AccountCompanyGuardTests exactly.</summary>
public class GeneralLedgerCompanyGuardTests
{
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public void FiscalYear_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var fiscalYear = FiscalYear.Open(Guid.NewGuid(), Guid.NewGuid(), "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 4, ActorId);

        var act = () => fiscalYear.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void FiscalYear_EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var fiscalYear = FiscalYear.Open(Guid.NewGuid(), companyId, "FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 4, ActorId);

        var act = () => fiscalYear.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }

    [Fact]
    public void PostingRule_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var rule = PostingRule.Create(Guid.NewGuid(), Guid.NewGuid(), "InventoryValuePosted", null, Guid.NewGuid(), Guid.NewGuid(), ActorId);

        var act = () => rule.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void PostingRule_EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var rule = PostingRule.Create(Guid.NewGuid(), companyId, "InventoryValuePosted", null, Guid.NewGuid(), Guid.NewGuid(), ActorId);

        var act = () => rule.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }

    [Fact]
    public void JournalEntry_EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var entry = JournalEntry.Create(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new DateOnly(2026, 1, 15), "Test", null, null,
            [new JournalEntryLineInput(Guid.NewGuid(), 100, 0, null, null), new JournalEntryLineInput(Guid.NewGuid(), 0, 100, null, null)],
            ActorId);

        var act = () => entry.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void JournalEntry_EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var entry = JournalEntry.Create(
            Guid.NewGuid(), companyId, Guid.NewGuid(), new DateOnly(2026, 1, 15), "Test", null, null,
            [new JournalEntryLineInput(Guid.NewGuid(), 100, 0, null, null), new JournalEntryLineInput(Guid.NewGuid(), 0, 100, null, null)],
            ActorId);

        var act = () => entry.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }
}
