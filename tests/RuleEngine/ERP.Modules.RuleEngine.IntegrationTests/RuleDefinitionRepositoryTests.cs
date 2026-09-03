using ERP.Modules.RuleEngine.Domain.RuleDefinitions;
using ERP.Modules.RuleEngine.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.RuleEngine.IntegrationTests;

public class RuleDefinitionRepositoryTests : IDisposable
{
    private readonly RuleEngineDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static RuleDefinition BuildActivatableDefinition(Guid tenantId, string code, int priority = 10)
    {
        var definition = RuleDefinition.Create(tenantId, code, "Discount Cap", "Sales.Discount", "desc", priority, null, null, ActorId);
        definition.AddCondition("CustomerCategory", RuleOperator.Equals, "VIP", ActorId);
        definition.AddAction("Cap", "LineDiscountPercentage", "20", ActorId);
        return definition;
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithConditionsAndActions()
    {
        var repository = new RuleDefinitionRepository(_factory.Context);
        var tenantId = Guid.NewGuid();

        var definition = BuildActivatableDefinition(tenantId, "vip-discount");

        repository.Add(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(definition.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("VIP-DISCOUNT");
        reloaded.Conditions.Should().ContainSingle(c => c.Field == "CustomerCategory" && c.Value == "VIP");
        reloaded.Actions.Should().ContainSingle(a => a.ActionType == "Cap" && a.TargetField == "LineDiscountPercentage");
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToTenantAndVersion()
    {
        var repository = new RuleDefinitionRepository(_factory.Context);
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();

        var definition = BuildActivatableDefinition(tenant1, "vip-discount");
        repository.Add(definition);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(tenant1, "VIP-DISCOUNT", 1)).Should().BeTrue();
        (await repository.CodeExistsAsync(tenant1, "VIP-DISCOUNT", 2)).Should().BeFalse();
        (await repository.CodeExistsAsync(tenant2, "VIP-DISCOUNT", 1)).Should().BeFalse();
    }

    [Fact]
    public async Task ArchivedDefinition_Should_BeExcluded_By_DefaultQueryFilter()
    {
        var repository = new RuleDefinitionRepository(_factory.Context);
        var definition = BuildActivatableDefinition(Guid.NewGuid(), "vip-discount");
        repository.Add(definition);
        await _factory.Context.SaveChangesAsync();

        definition.Activate(ActorId);
        definition.Deactivate(ActorId);
        definition.Archive(ActorId);
        repository.Update(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await repository.GetByIdAsync(definition.Id)).Should().BeNull();
    }

    [Fact]
    public async Task GetActiveByCodeAsync_Should_EnforceAtMostOneActiveVersionPerCode()
    {
        var repository = new RuleDefinitionRepository(_factory.Context);
        var tenantId = Guid.NewGuid();

        var v1 = BuildActivatableDefinition(tenantId, "vip-discount");
        repository.Add(v1);
        await _factory.Context.SaveChangesAsync();
        v1.Activate(ActorId);
        repository.Update(v1);
        await _factory.Context.SaveChangesAsync();

        (await repository.GetActiveByCodeAsync(tenantId, "VIP-DISCOUNT"))!.Id.Should().Be(v1.Id);

        // Simulate the Application-layer invariant: deactivate the current Active version before
        // activating a new one for the same Code (see ActivateRuleDefinitionCommandHandler).
        var v2 = v1.CreateNewVersion(ActorId);
        repository.Update(v1);
        repository.Add(v2);
        await _factory.Context.SaveChangesAsync();

        var currentActive = await repository.GetActiveByCodeAsync(tenantId, "VIP-DISCOUNT");
        currentActive!.Deactivate(ActorId);
        repository.Update(currentActive);
        v2.Activate(ActorId);
        repository.Update(v2);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var active = await repository.GetActiveByCodeAsync(tenantId, "VIP-DISCOUNT");
        active.Should().NotBeNull();
        active!.Id.Should().Be(v2.Id);
        active.Version.Should().Be(2);
    }

    [Fact]
    public async Task GetActiveByCategoryAsync_Should_ReturnOnlyActiveRules_OrderedByPriority()
    {
        var repository = new RuleDefinitionRepository(_factory.Context);
        var tenantId = Guid.NewGuid();

        var high = BuildActivatableDefinition(tenantId, "high-priority", priority: 1);
        var low = BuildActivatableDefinition(tenantId, "low-priority", priority: 5);
        var draft = BuildActivatableDefinition(tenantId, "still-draft", priority: 2);

        repository.Add(high);
        repository.Add(low);
        repository.Add(draft);
        await _factory.Context.SaveChangesAsync();

        high.Activate(ActorId);
        low.Activate(ActorId);
        repository.Update(high);
        repository.Update(low);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var results = await repository.GetActiveByCategoryAsync(tenantId, "Sales.Discount");

        results.Should().HaveCount(2);
        results.Select(r => r.Code).Should().ContainInOrder("HIGH-PRIORITY", "LOW-PRIORITY");
    }

    public void Dispose() => _factory.Dispose();
}
