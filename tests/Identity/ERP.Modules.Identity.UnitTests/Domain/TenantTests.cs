using ERP.Modules.Identity.Domain.Tenants;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Identity.UnitTests.Domain;

public class TenantTests
{
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public void Create_Should_CreateActiveTenant()
    {
        var tenant = Tenant.Create("acme", "Acme Corp", ActorId);

        tenant.Code.Should().Be("ACME");
        tenant.Status.Should().Be(TenantStatus.Active);
        tenant.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "TenantCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_CodeMissing()
    {
        var act = () => Tenant.Create("  ", "Acme Corp", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "TENANT_CODE_REQUIRED");
    }

    [Fact]
    public void Suspend_Should_Throw_When_AlreadySuspended()
    {
        var tenant = Tenant.Create("acme", "Acme Corp", ActorId);
        tenant.Suspend(ActorId);

        var act = () => tenant.Suspend(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "TENANT_INVALID_TRANSITION");
    }

    [Fact]
    public void Activate_Should_TransitionBackToActive_When_Suspended()
    {
        var tenant = Tenant.Create("acme", "Acme Corp", ActorId);
        tenant.Suspend(ActorId);

        tenant.Activate(ActorId);

        tenant.Status.Should().Be(TenantStatus.Active);
    }

    [Fact]
    public void Activate_Should_Throw_When_NotSuspended()
    {
        var tenant = Tenant.Create("acme", "Acme Corp", ActorId);

        var act = () => tenant.Activate(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "TENANT_INVALID_TRANSITION");
    }
}
