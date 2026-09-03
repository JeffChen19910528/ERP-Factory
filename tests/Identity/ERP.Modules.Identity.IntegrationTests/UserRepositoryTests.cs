using ERP.Modules.Identity.Domain.Users;
using ERP.Modules.Identity.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Identity.IntegrationTests;

public class UserRepositoryTests : IDisposable
{
    private readonly IdentityDbContextFactory _factory = new();
    private readonly IPasswordHasher _hasher = new FakePasswordHasher();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate_WithChildEntities()
    {
        var repository = new UserRepository(_factory.Context);
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var roleId = Guid.NewGuid();

        var user = User.Create(tenantId, "jane.doe", "Jane Doe", "jane@example.com", "P@ssw0rd123!", companyId, roleId, _hasher, Guid.NewGuid());
        repository.Add(user);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(user.Id);

        reloaded.Should().NotBeNull();
        reloaded!.UserName.Should().Be("jane.doe");
        reloaded.Email.Value.Should().Be("jane@example.com");
        reloaded.Companies.Should().ContainSingle(c => c.CompanyId == companyId && c.IsDefault);
        reloaded.Roles.Should().ContainSingle(r => r.RoleId == roleId);
    }

    [Fact]
    public async Task UserNameExistsAsync_Should_ReturnTrue_When_UserNameTaken()
    {
        var repository = new UserRepository(_factory.Context);
        var tenantId = Guid.NewGuid();

        var user = User.Create(tenantId, "existing.user", "Existing", "existing@example.com", "P@ssw0rd123!", Guid.NewGuid(), Guid.NewGuid(), _hasher, Guid.NewGuid());
        repository.Add(user);
        await _factory.Context.SaveChangesAsync();

        (await repository.UserNameExistsAsync(tenantId, "existing.user")).Should().BeTrue();
        (await repository.UserNameExistsAsync(tenantId, "nobody")).Should().BeFalse();
    }

    [Fact]
    public async Task SoftDeletedUser_Should_BeExcluded_By_DefaultQueryFilter()
    {
        var repository = new UserRepository(_factory.Context);
        var user = User.Create(Guid.NewGuid(), "to.delete", "To Delete", "delete@example.com", "P@ssw0rd123!", Guid.NewGuid(), Guid.NewGuid(), _hasher, Guid.NewGuid());
        repository.Add(user);
        await _factory.Context.SaveChangesAsync();

        user.Delete(Guid.NewGuid(), actorIsSelf: false);
        repository.Update(user);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await repository.GetByIdAsync(user.Id)).Should().BeNull();
    }

    public void Dispose() => _factory.Dispose();

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public string Hash(string plainTextPassword) => $"HASHED:{plainTextPassword}";
        public bool Verify(string plainTextPassword, string passwordHash) => passwordHash == $"HASHED:{plainTextPassword}";
        public bool NeedsRehash(string passwordHash) => !passwordHash.StartsWith("HASHED:", StringComparison.Ordinal);
    }
}
