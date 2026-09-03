using ERP.Modules.RfDevice.Application.Sessions.Commands.LoginDevice;
using ERP.Modules.RfDevice.Application.Sessions.Commands.LogoutDevice;
using ERP.Modules.RfDevice.Application.Sessions.Commands.RecordHeartbeat;
using ERP.Modules.RfDevice.Application.Sessions.Queries.GetDeviceOnlineStatus;
using ERP.Modules.RfDevice.Domain.Sessions;
using ERP.Modules.RfDevice.Infrastructure.Persistence;
using ERP.Modules.RfDevice.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using MediatR;
using Moq;
using IRfDeviceSessionRepository = global::ERP.Modules.RfDevice.Domain.Sessions.IRfDeviceSessionRepository;

namespace ERP.Modules.RfDevice.IntegrationTests.Sessions;

/// <summary>
/// True end-to-end proof of the Session pipeline against a real SQLite-backed repository/unit of work:
/// Login supersedes a prior Active session (Business Rule 2); Heartbeat/online-status computation
/// (Business Rule 3); Logout.
/// </summary>
public class RfDeviceSessionPipelineEndToEndTests : IDisposable
{
    private readonly RfDeviceDbContextFactory _dbFactory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid DeviceId = Guid.NewGuid();

    private IRfDeviceSessionRepository SessionRepo() => new RfDeviceSessionRepository(_dbFactory.Context);

    private FakeCurrentUserContext CurrentUser() => new(TenantId, CompanyId, ActorId, "Alice");

    [Fact]
    public async Task Login_Should_SupersedePriorActiveSession()
    {
        var currentUser = CurrentUser();
        var unitOfWork = new RfDeviceUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var loginHandler = new LoginDeviceCommandHandler(SessionRepo(), unitOfWork, currentUser);

        var firstSessionId = await loginHandler.Handle(new LoginDeviceCommand(DeviceId, Guid.NewGuid()), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var secondSessionId = await loginHandler.Handle(new LoginDeviceCommand(DeviceId, Guid.NewGuid()), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var firstSession = await SessionRepo().GetByIdAsync(firstSessionId);
        var secondSession = await SessionRepo().GetByIdAsync(secondSessionId);

        firstSession!.Status.Should().Be(RfDeviceSessionStatus.Ended);
        secondSession!.Status.Should().Be(RfDeviceSessionStatus.Active);

        var activeForDevice = await SessionRepo().GetActiveByDeviceIdAsync(DeviceId);
        activeForDevice!.Id.Should().Be(secondSessionId);
    }

    [Fact]
    public async Task Heartbeat_Then_OnlineStatus_Should_ReflectRecency()
    {
        var currentUser = CurrentUser();
        var unitOfWork = new RfDeviceUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var sessionId = await new LoginDeviceCommandHandler(SessionRepo(), unitOfWork, currentUser)
            .Handle(new LoginDeviceCommand(DeviceId, Guid.NewGuid()), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var onlineStatusHandler = new GetDeviceOnlineStatusQueryHandler(SessionRepo(), currentUser);
        var afterLogin = await onlineStatusHandler.Handle(new GetDeviceOnlineStatusQuery(DeviceId), CancellationToken.None);
        afterLogin.IsOnline.Should().BeTrue();

        await new RecordHeartbeatCommandHandler(SessionRepo(), unitOfWork, currentUser).Handle(new RecordHeartbeatCommand(sessionId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var afterHeartbeat = await onlineStatusHandler.Handle(new GetDeviceOnlineStatusQuery(DeviceId), CancellationToken.None);
        afterHeartbeat.IsOnline.Should().BeTrue();
    }

    [Fact]
    public async Task Logout_Should_EndSession_And_MakeDeviceOffline()
    {
        var currentUser = CurrentUser();
        var unitOfWork = new RfDeviceUnitOfWork(_dbFactory.Context, Mock.Of<IPublisher>());
        var sessionId = await new LoginDeviceCommandHandler(SessionRepo(), unitOfWork, currentUser)
            .Handle(new LoginDeviceCommand(DeviceId, Guid.NewGuid()), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        await new LogoutDeviceCommandHandler(SessionRepo(), unitOfWork, currentUser).Handle(new LogoutDeviceCommand(sessionId), CancellationToken.None);
        _dbFactory.Context.ChangeTracker.Clear();

        var status = await new GetDeviceOnlineStatusQueryHandler(SessionRepo(), currentUser).Handle(new GetDeviceOnlineStatusQuery(DeviceId), CancellationToken.None);

        status.IsOnline.Should().BeFalse();
        status.ActiveSessionId.Should().BeNull();
    }

    public void Dispose() => _dbFactory.Dispose();
}
