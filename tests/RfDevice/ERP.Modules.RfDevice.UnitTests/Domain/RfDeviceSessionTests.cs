using ERP.Modules.RfDevice.Domain.Sessions;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.RfDevice.UnitTests.Domain;

public class RfDeviceSessionTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid DeviceId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static readonly DateTimeOffset Now = new(2026, 7, 20, 12, 0, 0, TimeSpan.Zero);

    private static RfDeviceSession CreateSession() => RfDeviceSession.Login(TenantId, CompanyId, DeviceId, UserId, Now, ActorId);

    [Fact]
    public void Login_Should_SetActiveStatus()
    {
        var session = CreateSession();

        session.Status.Should().Be(RfDeviceSessionStatus.Active);
        session.StartedAt.Should().Be(Now);
        session.LastHeartbeatAt.Should().Be(Now);
    }

    [Fact]
    public void Login_Should_Throw_When_DeviceIdEmpty()
    {
        var act = () => RfDeviceSession.Login(TenantId, CompanyId, Guid.Empty, UserId, Now, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "RF_DEVICE_SESSION_DEVICE_REQUIRED");
    }

    [Fact]
    public void End_Should_TransitionToEnded()
    {
        var session = CreateSession();

        session.End(ActorId, Now.AddMinutes(5));

        session.Status.Should().Be(RfDeviceSessionStatus.Ended);
        session.EndedAt.Should().Be(Now.AddMinutes(5));
    }

    [Fact]
    public void End_Should_BeIdempotent_WhenAlreadyEnded()
    {
        var session = CreateSession();
        session.End(ActorId, Now.AddMinutes(5));

        var act = () => session.End(ActorId, Now.AddMinutes(10));

        act.Should().NotThrow();
        session.EndedAt.Should().Be(Now.AddMinutes(5));
    }

    [Fact]
    public void RecordHeartbeat_Should_UpdateLastHeartbeatAt()
    {
        var session = CreateSession();

        session.RecordHeartbeat(Now.AddMinutes(1), ActorId);

        session.LastHeartbeatAt.Should().Be(Now.AddMinutes(1));
    }

    [Fact]
    public void RecordHeartbeat_Should_Throw_When_NotActive()
    {
        var session = CreateSession();
        session.End(ActorId, Now);

        var act = () => session.RecordHeartbeat(Now.AddMinutes(1), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "RF_DEVICE_SESSION_NOT_ACTIVE");
    }

    [Fact]
    public void IsOnline_Should_BeTrue_WithinThreshold()
    {
        var session = CreateSession();

        session.IsOnline(Now.AddSeconds(10), TimeSpan.FromMinutes(2)).Should().BeTrue();
    }

    [Fact]
    public void IsOnline_Should_BeFalse_BeyondThreshold()
    {
        var session = CreateSession();

        session.IsOnline(Now.AddMinutes(5), TimeSpan.FromMinutes(2)).Should().BeFalse();
    }

    [Fact]
    public void IsOnline_Should_BeFalse_WhenEnded_EvenWithinThreshold()
    {
        var session = CreateSession();
        session.End(ActorId, Now);

        session.IsOnline(Now.AddSeconds(1), TimeSpan.FromMinutes(2)).Should().BeFalse();
    }
}
