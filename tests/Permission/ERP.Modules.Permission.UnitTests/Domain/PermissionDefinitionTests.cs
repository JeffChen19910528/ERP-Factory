using ERP.Modules.Permission.Domain.Catalog;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Permission.UnitTests.Domain;

public class PermissionDefinitionTests
{
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public void Register_Should_BuildCodeFromSegments()
    {
        var definition = PermissionDefinition.Register("Sales", "Order", "Create", "Create sales orders", ActorId);

        definition.Code.Should().Be("Sales.Order.Create");
        definition.Status.Should().Be(PermissionDefinitionStatus.Active);
        definition.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "PermissionDefinitionRegistered");
    }

    [Theory]
    [InlineData("", "Order", "Create")]
    [InlineData("Sales", "", "Create")]
    [InlineData("Sales", "Order", "")]
    [InlineData("Sales.Extra", "Order", "Create")]
    public void Register_Should_Throw_When_SegmentInvalid(string module, string resource, string action)
    {
        var act = () => PermissionDefinition.Register(module, resource, action, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "PERMISSION_CODE_INVALID");
    }

    [Fact]
    public void Deprecate_Should_Throw_When_AlreadyDeprecated()
    {
        var definition = PermissionDefinition.Register("Sales", "Order", "Create", null, ActorId);
        definition.Deprecate(ActorId);

        var act = () => definition.Deprecate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "PERMISSION_ALREADY_DEPRECATED");
    }
}
