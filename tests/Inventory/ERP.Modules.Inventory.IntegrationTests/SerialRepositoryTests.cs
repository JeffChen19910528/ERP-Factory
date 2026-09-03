using ERP.Modules.Inventory.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using SerialAggregate = global::ERP.Modules.Inventory.Domain.Serials.Serial;

namespace ERP.Modules.Inventory.IntegrationTests;

public class SerialRepositoryTests : IDisposable
{
    private readonly InventoryDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static SerialAggregate NewSerial(Guid companyId, Guid productId, string serialNumber) =>
        SerialAggregate.Create(Guid.NewGuid(), companyId, productId, serialNumber, null, null, "remark", ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate()
    {
        var repository = new SerialRepository(_factory.Context);
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();

        var serial = NewSerial(companyId, productId, "SN-1");

        repository.Add(serial);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(serial.Id);

        reloaded.Should().NotBeNull();
        reloaded!.SerialNumber.Should().Be("SN-1");
    }

    [Fact]
    public async Task GetBySerialNumberAsync_Should_ReturnMatchingSerial()
    {
        var repository = new SerialRepository(_factory.Context);
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var serial = NewSerial(companyId, productId, "SN-2");

        repository.Add(serial);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await repository.GetBySerialNumberAsync(companyId, productId, "SN-2");

        found.Should().NotBeNull();
        found!.Id.Should().Be(serial.Id);
    }

    [Fact]
    public async Task Add_Should_Throw_When_DuplicateSerialNumber_ForSameProductAndCompany()
    {
        var companyId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var repository = new SerialRepository(_factory.Context);

        repository.Add(NewSerial(companyId, productId, "SN-3"));
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        new SerialRepository(_factory.Context).Add(NewSerial(companyId, productId, "SN-3"));
        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task ConcurrentUpdate_Should_ThrowConcurrencyException_When_RowVersionStale()
    {
        var serial = NewSerial(Guid.NewGuid(), Guid.NewGuid(), "SN-4");
        new SerialRepository(_factory.Context).Add(serial);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var repository = new SerialRepository(_factory.Context);
        var tracked = await repository.GetByIdAsync(serial.Id);
        tracked.Should().NotBeNull();

        tracked!.Quarantine(ActorId);

        var entry = _factory.Context.Entry(tracked);
        entry.OriginalValues[nameof(SerialAggregate.RowVersion)] = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

        var act = () => _factory.Context.SaveChangesAsync();

        await act.Should().ThrowAsync<Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException>();
    }

    public void Dispose() => _factory.Dispose();
}
