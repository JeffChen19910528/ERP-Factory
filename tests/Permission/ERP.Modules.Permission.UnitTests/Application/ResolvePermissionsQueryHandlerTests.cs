using ERP.Modules.Permission.Application.Roles.Queries.ResolvePermissions;
using ERP.Modules.Permission.Domain.Roles;
using FluentAssertions;
using Moq;
using Xunit;

namespace ERP.Modules.Permission.UnitTests.Application;

public class ResolvePermissionsQueryHandlerTests
{
    private readonly Mock<IRoleRepository> _roleRepository = new();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid TenantId = Guid.NewGuid();

    [Fact]
    public async Task Handle_Should_ReturnDistinctPermissions_From_ActiveRolesOnly()
    {
        var activeRole = Role.Create(TenantId, "sales-manager", "Sales Manager", null, false, ActorId);
        activeRole.GrantPermission("Sales.Order.Create", ActorId);
        activeRole.GrantPermission("Sales.Order.Read", ActorId);

        var disabledRole = Role.Create(TenantId, "sales-rep", "Sales Rep", null, false, ActorId);
        disabledRole.GrantPermission("Sales.Order.Read", ActorId);
        disabledRole.Disable(ActorId);

        _roleRepository
            .Setup(r => r.GetByIdsAsync(new[] { activeRole.Id, disabledRole.Id }, default))
            .ReturnsAsync(new[] { activeRole, disabledRole });

        var handler = new ResolvePermissionsQueryHandler(_roleRepository.Object);
        var result = await handler.Handle(new ResolvePermissionsQuery([activeRole.Id, disabledRole.Id]), default);

        result.Should().BeEquivalentTo(["Sales.Order.Create", "Sales.Order.Read"]);
    }

    [Fact]
    public async Task Handle_Should_ReturnEmpty_When_NoRolesFound()
    {
        _roleRepository.Setup(r => r.GetByIdsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), default))
            .ReturnsAsync([]);

        var handler = new ResolvePermissionsQueryHandler(_roleRepository.Object);
        var result = await handler.Handle(new ResolvePermissionsQuery([Guid.NewGuid()]), default);

        result.Should().BeEmpty();
    }
}
