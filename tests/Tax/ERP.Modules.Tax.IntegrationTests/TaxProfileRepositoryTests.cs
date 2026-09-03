using ERP.Modules.Tax.Domain.TaxProfiles;
using ERP.Modules.Tax.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Tax.IntegrationTests;

public class TaxProfileRepositoryTests : IDisposable
{
    private readonly TaxDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithRates()
    {
        var repository = new TaxProfileRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();

        var profile = TaxProfile.Create(tenantId, companyId, "vat-std", "Standard VAT", TaxType.Vat, ActorId);
        profile.AddRate(5, new DateOnly(2026, 1, 1), null, ActorId);

        repository.Add(profile);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(profile.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("VAT-STD");
        reloaded.Rates.Should().ContainSingle(r => r.Rate == 5);
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new TaxProfileRepository(_factory.Context);
        var companyId1 = Guid.NewGuid();
        var companyId2 = Guid.NewGuid();

        var profile = TaxProfile.Create(Guid.NewGuid(), companyId1, "vat-std", "Standard VAT", TaxType.Vat, ActorId);
        repository.Add(profile);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId1, "VAT-STD")).Should().BeTrue();
        (await repository.CodeExistsAsync(companyId2, "VAT-STD")).Should().BeFalse();
    }

    [Fact]
    public async Task ArchivedProfile_Should_BeExcluded_By_DefaultQueryFilter()
    {
        var repository = new TaxProfileRepository(_factory.Context);
        var profile = TaxProfile.Create(Guid.NewGuid(), Guid.NewGuid(), "vat-std", "Standard VAT", TaxType.Vat, ActorId);
        repository.Add(profile);
        await _factory.Context.SaveChangesAsync();

        profile.Activate(ActorId);
        profile.Deactivate(ActorId);
        profile.Archive(ActorId);
        repository.Update(profile);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await repository.GetByIdAsync(profile.Id)).Should().BeNull();
    }

    public void Dispose() => _factory.Dispose();
}
