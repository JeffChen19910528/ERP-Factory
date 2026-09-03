using ERP.Modules.Sales.Domain.CommissionPlans;
using ERP.Modules.Sales.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;
using CommissionPlanAggregate = global::ERP.Modules.Sales.Domain.CommissionPlans.CommissionPlan;

namespace ERP.Modules.Sales.IntegrationTests;

public class CommissionPlanRepositoryTests : IDisposable
{
    private readonly SalesDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static readonly CommissionRateTier[] Tiers = [new(0m, 10000m, 2m), new(10000m, null, 3m)];

    private static CommissionPlanAggregate Create(Guid tenantId, Guid companyId, string code = "STANDARD") =>
        CommissionPlanAggregate.Create(
            tenantId, companyId, code, "Standard Plan", null, null, new DateOnly(2026, 1, 1), null, 5, Tiers, ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_IncludingTiers()
    {
        var repository = new CommissionPlanRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var plan = Create(tenantId, companyId);

        repository.Add(plan);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(plan.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("STANDARD");
        reloaded.Tiers.Should().HaveCount(2);
        reloaded.Tiers.First().RatePercentage.Should().Be(2m);
        reloaded.Tiers.Last().ToAmount.Should().BeNull();
    }

    [Fact]
    public async Task GetByCodeAsync_Should_ReturnEveryVersion_ForTheSameCode()
    {
        var repository = new CommissionPlanRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        var v1 = Create(tenantId, companyId, code: "VERSIONED");
        v1.Activate(ActorId);
        v1.AttachRuleDefinition(Guid.NewGuid(), ActorId);
        var v2 = v1.CreateNewVersion(ActorId);

        repository.Add(v1);
        repository.Add(v2);
        var otherCode = Create(tenantId, companyId, code: "OTHER");
        repository.Add(otherCode);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var results = await repository.GetByCodeAsync(tenantId, "VERSIONED");

        results.Should().HaveCount(2);
        results.Should().Contain(p => p.Id == v1.Id && p.Version == 1);
        results.Should().Contain(p => p.Id == v2.Id && p.Version == 2);
    }

    [Fact]
    public async Task GetActiveByCompanyAsync_Should_ReturnOnlyActiveLinkedPlans()
    {
        var repository = new CommissionPlanRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        var active = Create(tenantId, companyId, code: "ACTIVE1");
        active.Activate(ActorId);
        active.AttachRuleDefinition(Guid.NewGuid(), ActorId);

        var draft = Create(tenantId, companyId, code: "DRAFT1");

        repository.Add(active);
        repository.Add(draft);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var results = await repository.GetActiveByCompanyAsync(companyId);

        results.Should().ContainSingle(p => p.Id == active.Id);
    }

    /// <summary>Concurrency test - same technique PromotionRepositoryTests uses.</summary>
    [Fact]
    public async Task Update_Should_ThrowConcurrencyConflict_When_RowVersion_ChangedSinceLoad()
    {
        var repository = new CommissionPlanRepository(_factory.Context);
        var plan = Create(Guid.NewGuid(), Guid.NewGuid());
        repository.Add(plan);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var tracked = await repository.GetByIdAsync(plan.Id);
        tracked!.Activate(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(CommissionPlanAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}
