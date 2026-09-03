using ERP.BuildingBlocks.Application;
using ERP.BuildingBlocks.Application.Inventory;
using ERP.Modules.Finance.Application.Accounts.Commands.CreateAccount;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;
using ERP.Modules.Finance.Application.JournalEntries.Queries.SearchJournalEntries;
using ERP.Modules.Finance.Application.PostingRules.Commands.CreatePostingRule;
using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Domain.JournalEntries;
using ERP.Modules.Finance.Infrastructure.Persistence;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IJournalEntryRepository = global::ERP.Modules.Finance.Domain.JournalEntries.IJournalEntryRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;
using IPostingRuleRepository = global::ERP.Modules.Finance.Domain.PostingRules.IPostingRuleRepository;

namespace ERP.Modules.Finance.IntegrationTests;

/// <summary>
/// Publishes a real (shared, mirrored) InventoryTransactionPosted/InventoryValuePosted/InventoryCostAdjusted
/// notification through a real MediatR container and asserts the correct automatic Journal Entry was created
/// and posted (or correctly skipped when no rule/period matches) - docs/specifications/usecases/finance/
/// GeneralLedger.md's own Integration Test list.
/// </summary>
public class InventoryEventAutoPostingIntegrationTests : IDisposable
{
    private readonly FinanceDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly DateOnly EffectiveDate = new(2026, 1, 1);
    private readonly ServiceProvider _provider;

    public InventoryEventAutoPostingIntegrationTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(_dbFactory.Context);
        services.AddScoped<ICurrentUserContext>(_ => new FakeCurrentUserContext(TenantId, CompanyId, ActorId, "Alice"));

        services.AddScoped<IUnitOfWork>(sp => new FinanceUnitOfWork(sp.GetRequiredService<FinanceDbContext>(), sp.GetRequiredService<IPublisher>()));
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IFiscalYearRepository, FiscalYearRepository>();
        services.AddScoped<IPostingRuleRepository, PostingRuleRepository>();
        services.AddScoped<IJournalEntryRepository, JournalEntryRepository>();
        services.AddScoped<ILedgerBalanceRepository, LedgerBalanceRepository>();
        services.AddScoped<ICurrencyValidationService>(_ => Mock.Of<ICurrencyValidationService>());

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(ERP.Modules.Finance.Application.DependencyInjection).Assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddScoped<ERP.Modules.Finance.Application.LedgerBalances.Services.LedgerBalancePostingService>();
        services.AddScoped<ERP.Modules.Finance.Application.JournalEntries.Services.AutomaticPostingResolver>();

        _provider = services.BuildServiceProvider();
    }

    private async Task<(Guid DebitAccountId, Guid CreditAccountId, Guid FirstPeriodId)> SetupAsync(ISender sender)
    {
        var debitId = await sender.Send(
            new CreateAccountCommand("1001", "Inventory Asset", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Inventory, null, true, null, EffectiveDate, null));
        var creditId = await sender.Send(
            new CreateAccountCommand("5001", "COGS", AccountGroup.Expense, AccountCategory.CostOfGoodsSold, AccountType.CostOfGoodsSold, null, true, null, EffectiveDate, null));
        var fiscalYearId = await sender.Send(new OpenFiscalYearCommand("FY2026", new DateOnly(2026, 1, 1), new DateOnly(2027, 1, 1), 12));

        var fiscalYearRepository = _provider.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId);
        var firstPeriodId = fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).First().Id;

        return (debitId, creditId, firstPeriodId);
    }

    [Fact]
    public async Task InventoryValuePosted_Should_CreateAndPostBalancedJournalEntry_When_ActiveRuleConfigured()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();

        var (debitAccountId, creditAccountId, _) = await SetupAsync(sender);
        await sender.Send(new CreatePostingRuleCommand(nameof(InventoryValuePosted), null, debitAccountId, creditAccountId));

        var costingPolicyId = Guid.NewGuid();
        var notification = new InventoryValuePosted(
            costingPolicyId, TenantId, CompanyId, Guid.NewGuid(), Guid.NewGuid(), "Average", 10m, 25m, 250m, null,
            new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero));

        await publisher.Publish(notification);

        var journalEntryRepository = scope.ServiceProvider.GetRequiredService<IJournalEntryRepository>();
        var entries = await journalEntryRepository.GetAllByCompanyAsync(CompanyId);

        entries.Should().ContainSingle();
        var entry = entries.Single();
        entry.Status.Should().Be(JournalEntryStatus.Posted);
        entry.SourceReferenceType.Should().Be("Inventory.CostingPolicy");
        entry.SourceReferenceId.Should().Be(costingPolicyId);
        entry.TotalDebit.Should().Be(250m);
        entry.TotalCredit.Should().Be(250m);
    }

    [Fact]
    public async Task InventoryValuePosted_Should_SkipSilently_When_NoActiveRuleConfigured()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();

        await SetupAsync(sender);

        var notification = new InventoryValuePosted(
            Guid.NewGuid(), TenantId, CompanyId, Guid.NewGuid(), Guid.NewGuid(), "Average", 10m, 25m, 250m, null,
            new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero));

        var act = () => publisher.Publish(notification);
        await act.Should().NotThrowAsync();

        var journalEntryRepository = scope.ServiceProvider.GetRequiredService<IJournalEntryRepository>();
        var entries = await journalEntryRepository.GetAllByCompanyAsync(CompanyId);
        entries.Should().BeEmpty();
    }

    [Fact]
    public async Task InventoryTransactionPosted_Should_SkipSilently_When_UnitCostIsNull()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();

        var (debitAccountId, creditAccountId, _) = await SetupAsync(sender);
        await sender.Send(new CreatePostingRuleCommand(nameof(InventoryTransactionPosted), "Out", debitAccountId, creditAccountId));

        var notification = new InventoryTransactionPosted(
            Guid.NewGuid(), TenantId, CompanyId, Guid.NewGuid(), Guid.NewGuid(), "Issue", "Out", 5m, "Purchase.PurchaseReturnLine",
            Guid.NewGuid(), UnitCost: null);

        await publisher.Publish(notification);

        var journalEntryRepository = scope.ServiceProvider.GetRequiredService<IJournalEntryRepository>();
        var entries = await journalEntryRepository.GetAllByCompanyAsync(CompanyId);
        entries.Should().BeEmpty("an Issue's null UnitCost must never be posted with an invented amount");
    }

    [Fact]
    public async Task InventoryCostAdjusted_Should_CreateAndPostJournalEntry_When_ActiveRuleConfigured()
    {
        using var scope = _provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();

        var (debitAccountId, creditAccountId, _) = await SetupAsync(sender);
        await sender.Send(new CreatePostingRuleCommand(nameof(InventoryCostAdjusted), null, debitAccountId, creditAccountId));

        var adjustmentId = Guid.NewGuid();
        var notification = new InventoryCostAdjusted(
            adjustmentId, TenantId, CompanyId, Guid.NewGuid(), Guid.NewGuid(), 75m, null, "Write-down",
            new DateTimeOffset(2026, 4, 1, 0, 0, 0, TimeSpan.Zero));

        await publisher.Publish(notification);

        var journalEntryRepository = scope.ServiceProvider.GetRequiredService<IJournalEntryRepository>();
        var entries = await journalEntryRepository.GetAllByCompanyAsync(CompanyId);

        entries.Should().ContainSingle();
        entries.Single().SourceReferenceId.Should().Be(adjustmentId);
        entries.Single().TotalDebit.Should().Be(75m);
    }

    public void Dispose()
    {
        _provider.Dispose();
        _dbFactory.Dispose();
    }
}
