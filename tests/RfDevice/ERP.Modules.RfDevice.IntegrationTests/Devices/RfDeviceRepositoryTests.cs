using ERP.Modules.RfDevice.Domain.Devices;
using ERP.Modules.RfDevice.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using RfDeviceAggregate = global::ERP.Modules.RfDevice.Domain.Devices.RfDevice;

namespace ERP.Modules.RfDevice.IntegrationTests.Devices;

public class RfDeviceRepositoryTests : IDisposable
{
    private readonly RfDeviceDbContextFactory _factory = new();
    private readonly RfDeviceRepository _repository;

    public RfDeviceRepositoryTests()
    {
        _repository = new RfDeviceRepository(_factory.Context);
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var device = RfDeviceAggregate.Register(Guid.NewGuid(), Guid.NewGuid(), "RF-100", RfDeviceType.Handheld, "SN-1", "note", Guid.NewGuid());

        _repository.Add(device);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(device.Id);

        loaded.Should().NotBeNull();
        loaded!.DeviceCode.Should().Be("RF-100");
        loaded.DeviceType.Should().Be(RfDeviceType.Handheld);
    }

    [Fact]
    public async Task ExistsWithCodeAsync_Should_ScopePerCompany()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var device = RfDeviceAggregate.Register(Guid.NewGuid(), companyA, "RF-200", RfDeviceType.Tablet, null, null, Guid.NewGuid());

        _repository.Add(device);
        await _factory.Context.SaveChangesAsync();

        (await _repository.ExistsWithCodeAsync(companyA, "RF-200")).Should().BeTrue();
        (await _repository.ExistsWithCodeAsync(companyB, "RF-200")).Should().BeFalse();
    }

    public void Dispose() => _factory.Dispose();
}
