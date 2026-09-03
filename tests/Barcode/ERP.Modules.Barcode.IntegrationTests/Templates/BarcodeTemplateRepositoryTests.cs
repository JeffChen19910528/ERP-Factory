using ERP.Modules.Barcode.Domain.Templates;
using ERP.Modules.Barcode.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Barcode.IntegrationTests.Templates;

public class BarcodeTemplateRepositoryTests : IDisposable
{
    private readonly BarcodeDbContextFactory _factory = new();
    private readonly BarcodeTemplateRepository _repository;

    public BarcodeTemplateRepositoryTests()
    {
        _repository = new BarcodeTemplateRepository(_factory.Context);
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip_WithGs1Elements()
    {
        var template = BarcodeTemplate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "Product GS1", BarcodeSymbology.Gs1, null,
            [new Gs1ElementInput("01", "GTIN", 0), new Gs1ElementInput("21", "SerialNumber", 1)], null, Guid.NewGuid());

        _repository.Add(template);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(template.Id);

        loaded.Should().NotBeNull();
        loaded!.Symbology.Should().Be(BarcodeSymbology.Gs1);
        loaded.Gs1Elements.Should().HaveCount(2);
    }

    [Fact]
    public async Task SoftDeletedTemplate_Should_Not_BeReturned_ByDefaultQuery()
    {
        var template = BarcodeTemplate.Create(Guid.NewGuid(), Guid.NewGuid(), "Ean13", BarcodeSymbology.Ean13, "{Code}", [], null, Guid.NewGuid());
        template.Delete(Guid.NewGuid());
        _repository.Add(template);
        await _factory.Context.SaveChangesAsync();

        var loaded = await _repository.GetByIdAsync(template.Id);

        loaded.Should().BeNull();
    }

    public void Dispose() => _factory.Dispose();
}
