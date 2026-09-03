using ERP.Modules.Finance.Domain.PostingRules;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.PostingRules;

public class PostingRuleRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly PostingRuleRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    public PostingRuleRepositoryTests() => _repository = new PostingRuleRepository(_factory.Context);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var rule = PostingRule.Create(TenantId, CompanyId, "InventoryTransactionPosted", "In", Guid.NewGuid(), Guid.NewGuid(), ActorId);
        _repository.Add(rule);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(rule.Id);

        loaded.Should().NotBeNull();
        loaded!.EventType.Should().Be("InventoryTransactionPosted");
        loaded.Direction.Should().Be("In");
        loaded.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task GetActiveByEventAsync_Should_FindOnlyActiveMatch()
    {
        var rule = PostingRule.Create(TenantId, CompanyId, "InventoryValuePosted", null, Guid.NewGuid(), Guid.NewGuid(), ActorId);
        _repository.Add(rule);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await _repository.GetActiveByEventAsync(CompanyId, "InventoryValuePosted", null);
        found.Should().NotBeNull();

        var notFound = await _repository.GetActiveByEventAsync(CompanyId, "InventoryCostAdjusted", null);
        notFound.Should().BeNull();
    }

    [Fact]
    public async Task GetActiveByEventAsync_Should_ExcludeDeactivatedRules()
    {
        var rule = PostingRule.Create(TenantId, CompanyId, "InventoryValuePosted", null, Guid.NewGuid(), Guid.NewGuid(), ActorId);
        rule.Deactivate(ActorId);
        _repository.Add(rule);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await _repository.GetActiveByEventAsync(CompanyId, "InventoryValuePosted", null);

        found.Should().BeNull();
    }

    public void Dispose() => _factory.Dispose();
}
