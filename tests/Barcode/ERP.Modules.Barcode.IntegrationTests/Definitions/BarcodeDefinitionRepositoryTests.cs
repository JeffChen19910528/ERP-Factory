using ERP.Modules.Barcode.Domain.Definitions;
using ERP.Modules.Barcode.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Barcode.IntegrationTests.Definitions;

public class BarcodeDefinitionRepositoryTests : IDisposable
{
    private readonly BarcodeDbContextFactory _factory = new();
    private readonly BarcodeDefinitionRepository _repository;

    public BarcodeDefinitionRepositoryTests()
    {
        _repository = new BarcodeDefinitionRepository(_factory.Context);
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var companyId = Guid.NewGuid();
        var templateId = Guid.NewGuid();
        var definition = BarcodeDefinition.Create(Guid.NewGuid(), companyId, "MasterData.Product", templateId, true, Guid.NewGuid());

        _repository.Add(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(definition.Id);

        loaded.Should().NotBeNull();
        loaded!.EntityType.Should().Be("MasterData.Product");
        loaded.IsDefault.Should().BeTrue();
    }

    [Fact]
    public async Task GetDefaultByEntityTypeAsync_Should_ReturnOnlyDefault()
    {
        var companyId = Guid.NewGuid();
        var templateId = Guid.NewGuid();

        var nonDefault = BarcodeDefinition.Create(Guid.NewGuid(), companyId, "MasterData.Product", templateId, false, Guid.NewGuid());
        var isDefault = BarcodeDefinition.Create(Guid.NewGuid(), companyId, "MasterData.Product", Guid.NewGuid(), true, Guid.NewGuid());
        _repository.Add(nonDefault);
        _repository.Add(isDefault);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var found = await _repository.GetDefaultByEntityTypeAsync(companyId, "MasterData.Product");

        found.Should().NotBeNull();
        found!.Id.Should().Be(isDefault.Id);
    }

    [Fact]
    public async Task ExistsDefaultForEntityTypeAsync_Should_ExcludeSpecifiedId()
    {
        var companyId = Guid.NewGuid();
        var definition = BarcodeDefinition.Create(Guid.NewGuid(), companyId, "MasterData.Product", Guid.NewGuid(), true, Guid.NewGuid());
        _repository.Add(definition);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.ExistsDefaultForEntityTypeAsync(companyId, "MasterData.Product")).Should().BeTrue();
        (await _repository.ExistsDefaultForEntityTypeAsync(companyId, "MasterData.Product", definition.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task AnyReferencingTemplateAsync_Should_DetectReference()
    {
        var templateId = Guid.NewGuid();
        var definition = BarcodeDefinition.Create(Guid.NewGuid(), Guid.NewGuid(), "MasterData.Product", templateId, false, Guid.NewGuid());
        _repository.Add(definition);
        await _factory.Context.SaveChangesAsync();

        (await _repository.AnyReferencingTemplateAsync(templateId)).Should().BeTrue();
        (await _repository.AnyReferencingTemplateAsync(Guid.NewGuid())).Should().BeFalse();
    }

    public void Dispose() => _factory.Dispose();
}
