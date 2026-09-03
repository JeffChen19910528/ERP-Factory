using ERP.Modules.RfDevice.Domain.Sessions;
using ERP.Modules.RfDevice.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.RfDevice.IntegrationTests.Sessions;

public class RfDeviceSessionRepositoryTests : IDisposable
{
    private readonly RfDeviceDbContextFactory _factory = new();
    private readonly RfDeviceSessionRepository _repository;

    public RfDeviceSessionRepositoryTests()
    {
        _repository = new RfDeviceSessionRepository(_factory.Context);
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var deviceId = Guid.NewGuid();
        var session = RfDeviceSession.Login(Guid.NewGuid(), Guid.NewGuid(), deviceId, Guid.NewGuid(), DateTimeOffset.UtcNow, Guid.NewGuid());

        _repository.Add(session);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(session.Id);

        loaded.Should().NotBeNull();
        loaded!.DeviceId.Should().Be(deviceId);
        loaded.Status.Should().Be(RfDeviceSessionStatus.Active);
    }

    [Fact]
    public async Task GetActiveByDeviceIdAsync_Should_ReturnOnlyActiveSession()
    {
        var deviceId = Guid.NewGuid();
        var actorId = Guid.NewGuid();
        var ended = RfDeviceSession.Login(Guid.NewGuid(), Guid.NewGuid(), deviceId, Guid.NewGuid(), DateTimeOffset.UtcNow.AddHours(-1), actorId);
        ended.End(actorId, DateTimeOffset.UtcNow.AddMinutes(-30));
        var active = RfDeviceSession.Login(Guid.NewGuid(), Guid.NewGuid(), deviceId, Guid.NewGuid(), DateTimeOffset.UtcNow, actorId);

        _repository.Add(ended);
        _repository.Add(active);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await _repository.GetActiveByDeviceIdAsync(deviceId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(active.Id);
    }

    public void Dispose() => _factory.Dispose();
}
