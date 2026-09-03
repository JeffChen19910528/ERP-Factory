using ERP.Modules.Organization.Domain.Companies;
using ERP.Modules.Organization.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Organization.IntegrationTests;

public class CompanyRepositoryTests : IDisposable
{
    private readonly OrganizationDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithAddressesAndSettings()
    {
        var repository = new CompanyRepository(_factory.Context);
        var tenantId = Guid.NewGuid();

        var company = Company.Create(tenantId, "acme", "Acme Corp", "12345678", "TAX-001", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorId);
        company.AddAddress("123 Main St", null, "Taipei", null, "10001", "TW", isPrimary: true, ActorId);
        company.SetSetting("theme", "dark", ActorId);

        repository.Add(company);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(company.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("ACME");
        reloaded.Addresses.Should().ContainSingle(a => a.City == "Taipei" && a.IsPrimary);
        reloaded.Settings.Should().ContainSingle(s => s.Key == "theme" && s.Value == "dark");
    }

    [Fact]
    public async Task CodeExistsAsync_Should_ReturnTrue_When_CodeTaken()
    {
        var repository = new CompanyRepository(_factory.Context);
        var company = Company.Create(Guid.NewGuid(), "acme", "Acme Corp", "12345678", "TAX-001", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorId);
        repository.Add(company);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync("acme")).Should().BeTrue();
        (await repository.CodeExistsAsync("other")).Should().BeFalse();
    }

    [Fact]
    public async Task ArchivedCompany_Should_BeExcluded_By_DefaultQueryFilter()
    {
        var repository = new CompanyRepository(_factory.Context);
        var company = Company.Create(Guid.NewGuid(), "acme", "Acme Corp", "12345678", "TAX-001", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), ActorId);
        repository.Add(company);
        await _factory.Context.SaveChangesAsync();

        company.SubmitForApproval(ActorId);
        company.Activate(ActorId);
        company.Deactivate(ActorId);
        company.Archive(ActorId);
        repository.Update(company);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await repository.GetByIdAsync(company.Id)).Should().BeNull();
    }

    public void Dispose() => _factory.Dispose();
}
