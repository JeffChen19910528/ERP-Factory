using ERP.Modules.Organization.Domain.Departments;
using ERP.Modules.Organization.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Organization.IntegrationTests;

public class DepartmentRepositoryTests : IDisposable
{
    private readonly OrganizationDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate()
    {
        var repository = new DepartmentRepository(_factory.Context);
        var companyId = Guid.NewGuid();

        var department = Department.Create(Guid.NewGuid(), companyId, "SALES", "Sales Department", null, ActorId);
        repository.Add(department);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(department.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Code.Should().Be("SALES");
        reloaded.CompanyId.Should().Be(companyId);
    }

    [Fact]
    public async Task CodeExistsAsync_Should_BeScopedToCompany()
    {
        var repository = new DepartmentRepository(_factory.Context);
        var companyId1 = Guid.NewGuid();
        var companyId2 = Guid.NewGuid();

        var department = Department.Create(Guid.NewGuid(), companyId1, "SALES", "Sales Department", null, ActorId);
        repository.Add(department);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(companyId1, "SALES")).Should().BeTrue();
        (await repository.CodeExistsAsync(companyId2, "SALES")).Should().BeFalse();
    }

    public void Dispose() => _factory.Dispose();
}
