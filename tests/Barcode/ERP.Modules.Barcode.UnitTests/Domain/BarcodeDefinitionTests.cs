using ERP.Modules.Barcode.Domain.Definitions;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Barcode.UnitTests.Domain;

public class BarcodeDefinitionTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid TemplateId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public void Create_Should_SetFields()
    {
        var definition = BarcodeDefinition.Create(TenantId, CompanyId, "MasterData.Product", TemplateId, true, ActorId);

        definition.EntityType.Should().Be("MasterData.Product");
        definition.BarcodeTemplateId.Should().Be(TemplateId);
        definition.IsDefault.Should().BeTrue();
    }

    [Fact]
    public void Create_Should_Throw_When_EntityTypeMissing()
    {
        var act = () => BarcodeDefinition.Create(TenantId, CompanyId, "", TemplateId, false, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BARCODE_DEFINITION_ENTITY_TYPE_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_TemplateIdEmpty()
    {
        var act = () => BarcodeDefinition.Create(TenantId, CompanyId, "MasterData.Product", Guid.Empty, false, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BARCODE_DEFINITION_TEMPLATE_REQUIRED");
    }

    [Fact]
    public void SetDefault_Then_ClearDefault_Should_ToggleFlag()
    {
        var definition = BarcodeDefinition.Create(TenantId, CompanyId, "MasterData.Product", TemplateId, false, ActorId);

        definition.SetDefault(ActorId);
        definition.IsDefault.Should().BeTrue();

        definition.ClearDefault(ActorId);
        definition.IsDefault.Should().BeFalse();
    }

    [Fact]
    public void Delete_Should_MarkDeleted()
    {
        var definition = BarcodeDefinition.Create(TenantId, CompanyId, "MasterData.Product", TemplateId, false, ActorId);

        definition.Delete(ActorId);

        definition.IsDeleted.Should().BeTrue();
    }
}
