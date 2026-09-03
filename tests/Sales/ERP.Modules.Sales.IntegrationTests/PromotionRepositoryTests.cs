using ERP.Modules.Sales.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;
using PromotionAggregate = global::ERP.Modules.Sales.Domain.Promotions.Promotion;
using PromotionType = global::ERP.Modules.Sales.Domain.Promotions.PromotionType;

namespace ERP.Modules.Sales.IntegrationTests;

public class PromotionRepositoryTests : IDisposable
{
    private readonly SalesDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static PromotionAggregate CreatePercentage(Guid tenantId, Guid companyId, string code = "SUMMER10", decimal discountValue = 10m) =>
        PromotionAggregate.Create(
            tenantId, companyId, code, "Summer Sale", PromotionType.Percentage, discountValue, null, null,
            new DateOnly(2026, 1, 1), null, priority: 5, null, null, null, null, ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate()
    {
        var repository = new PromotionRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var promotion = CreatePercentage(tenantId, companyId);

        repository.Add(promotion);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(promotion.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("SUMMER10");
        reloaded.DiscountValue.Should().Be(10m);
        reloaded.PromotionType.Should().Be(PromotionType.Percentage);
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip_CustomerAndProductEligibility()
    {
        var repository = new PromotionRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var promotion = PromotionAggregate.Create(
            tenantId, companyId, "SCOPED", "Scoped Promotion", PromotionType.Percentage, 10m, null, null,
            new DateOnly(2026, 1, 1), null, 5, [customerId], "VIP", [productId], "Electronics", ActorId);

        repository.Add(promotion);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(promotion.Id);

        reloaded!.CustomerIds.Should().ContainSingle(id => id == customerId);
        reloaded.CustomerCategory.Should().Be("VIP");
        reloaded.ProductIds.Should().ContainSingle(id => id == productId);
        reloaded.ProductCategory.Should().Be("Electronics");
    }

    [Fact]
    public async Task GetByCodeAsync_Should_ReturnEveryVersion_ForTheSameCode()
    {
        var repository = new PromotionRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        var v1 = CreatePercentage(tenantId, companyId, code: "VERSIONED");
        v1.Activate(ActorId);
        v1.AttachRuleDefinition(Guid.NewGuid(), ActorId);
        var v2 = v1.CreateNewVersion(ActorId);

        repository.Add(v1);
        repository.Add(v2);
        var otherCode = CreatePercentage(tenantId, companyId, code: "OTHER");
        repository.Add(otherCode);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var results = await repository.GetByCodeAsync(tenantId, "VERSIONED");

        results.Should().HaveCount(2);
        results.Should().Contain(p => p.Id == v1.Id && p.Version == 1);
        results.Should().Contain(p => p.Id == v2.Id && p.Version == 2);
    }

    [Fact]
    public async Task GetActiveByCompanyAsync_Should_ReturnOnlyActiveLinkedPromotions()
    {
        var repository = new PromotionRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        var active = CreatePercentage(tenantId, companyId, code: "ACTIVE1");
        active.Activate(ActorId);
        active.AttachRuleDefinition(Guid.NewGuid(), ActorId);

        var draft = CreatePercentage(tenantId, companyId, code: "DRAFT1");

        var otherCompany = CreatePercentage(tenantId, Guid.NewGuid(), code: "OTHERCO");
        otherCompany.Activate(ActorId);
        otherCompany.AttachRuleDefinition(Guid.NewGuid(), ActorId);

        repository.Add(active);
        repository.Add(draft);
        repository.Add(otherCompany);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var results = await repository.GetActiveByCompanyAsync(companyId);

        results.Should().ContainSingle(p => p.Id == active.Id);
    }

    /// <summary>Concurrency Test - same technique CustomerPriceRepositoryTests uses: overwrite the tracked
    /// entry's original RowVersion so EF Core's optimistic-concurrency UPDATE WHERE clause matches zero
    /// rows, proving two operators cannot silently clobber each other's edits.</summary>
    [Fact]
    public async Task Update_Should_ThrowConcurrencyConflict_When_RowVersion_ChangedSinceLoad()
    {
        var repository = new PromotionRepository(_factory.Context);
        var promotion = CreatePercentage(Guid.NewGuid(), Guid.NewGuid());
        repository.Add(promotion);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var tracked = await repository.GetByIdAsync(promotion.Id);
        tracked!.Activate(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(PromotionAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}
