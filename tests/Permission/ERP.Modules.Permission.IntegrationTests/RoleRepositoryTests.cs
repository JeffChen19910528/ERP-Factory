using ERP.Modules.Permission.Domain.Roles;
using ERP.Modules.Permission.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Permission.IntegrationTests;

public class RoleRepositoryTests : IDisposable
{
    private readonly PermissionDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripPermissions()
    {
        var repository = new RoleRepository(_factory.Context);
        var tenantId = Guid.NewGuid();

        var role = Role.Create(tenantId, "sales-manager", "Sales Manager", "desc", false, ActorId);
        role.GrantPermission("Sales.Order.Create", ActorId);
        role.GrantPermission("Sales.Order.Read", ActorId);

        repository.Add(role);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(role.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Permissions.Should().HaveCount(2);
        reloaded.Permissions.Select(p => p.PermissionCode).Should().Contain(["Sales.Order.Create", "Sales.Order.Read"]);
    }

    [Fact]
    public async Task CodeExistsAsync_Should_ReturnTrue_When_CodeTaken()
    {
        var repository = new RoleRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var role = Role.Create(tenantId, "finance-manager", "Finance Manager", null, false, ActorId);
        repository.Add(role);
        await _factory.Context.SaveChangesAsync();

        (await repository.CodeExistsAsync(tenantId, "finance-manager")).Should().BeTrue();
        (await repository.CodeExistsAsync(tenantId, "nonexistent")).Should().BeFalse();
    }

    [Fact]
    public async Task GetByIdsAsync_Should_ReturnOnlyMatchingRoles()
    {
        var repository = new RoleRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var role1 = Role.Create(tenantId, "role-1", "Role 1", null, false, ActorId);
        var role2 = Role.Create(tenantId, "role-2", "Role 2", null, false, ActorId);
        repository.Add(role1);
        repository.Add(role2);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var result = await repository.GetByIdsAsync([role1.Id]);

        result.Should().ContainSingle(r => r.Id == role1.Id);
    }

    public void Dispose() => _factory.Dispose();
}
