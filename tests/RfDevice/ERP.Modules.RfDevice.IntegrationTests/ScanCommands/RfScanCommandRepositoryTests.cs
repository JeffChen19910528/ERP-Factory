using ERP.Modules.RfDevice.Domain.ScanCommands;
using ERP.Modules.RfDevice.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using RfScanCommandAggregate = global::ERP.Modules.RfDevice.Domain.ScanCommands.RfScanCommand;

namespace ERP.Modules.RfDevice.IntegrationTests.ScanCommands;

public class RfScanCommandRepositoryTests : IDisposable
{
    private readonly RfDeviceDbContextFactory _factory = new();
    private readonly RfScanCommandRepository _repository;

    public RfScanCommandRepositoryTests()
    {
        _repository = new RfScanCommandRepository(_factory.Context);
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip_WithParsedFields()
    {
        var targetEntityId = Guid.NewGuid();
        var command = RfScanCommandAggregate.Receive(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "4006381333931",
            RfScanSymbology.Ean13, "MasterData.Product", targetEntityId, Guid.NewGuid());
        command.MarkParsedAndDispatched(new Dictionary<string, string> { ["Value"] = "4006381333931" }, Guid.NewGuid());

        _repository.Add(command);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(command.Id);

        loaded.Should().NotBeNull();
        loaded!.Status.Should().Be(RfScanCommandStatus.Dispatched);
        loaded.TargetEntityId.Should().Be(targetEntityId);
        loaded.ParsedFields.Should().ContainSingle(f => f.Key == "Value" && f.Value == "4006381333931");
    }

    [Fact]
    public async Task GetByClientScanIdAsync_Should_FindExistingScan_ForIdempotency()
    {
        var deviceId = Guid.NewGuid();
        var clientScanId = Guid.NewGuid();
        var command = RfScanCommandAggregate.Receive(
            Guid.NewGuid(), Guid.NewGuid(), deviceId, Guid.NewGuid(), clientScanId, "raw-value", RfScanSymbology.Code128, null, null, Guid.NewGuid());

        _repository.Add(command);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await _repository.GetByClientScanIdAsync(deviceId, clientScanId);

        found.Should().NotBeNull();
        found!.Id.Should().Be(command.Id);
    }

    public void Dispose() => _factory.Dispose();
}
