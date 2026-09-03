using ERP.Modules.Barcode.Domain.Templates;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Barcode.UnitTests.Domain;

public class BarcodeTemplateTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static BarcodeTemplate CreateEan13() =>
        BarcodeTemplate.Create(TenantId, CompanyId, "Product EAN13", BarcodeSymbology.Ean13, "{ProductCode}", [], null, ActorId);

    private static BarcodeTemplate CreateGs1() =>
        BarcodeTemplate.Create(
            TenantId, CompanyId, "Product GS1", BarcodeSymbology.Gs1, null,
            [new Gs1ElementInput("01", "GTIN", 0), new Gs1ElementInput("10", "BatchOrLot", 1), new Gs1ElementInput("21", "SerialNumber", 2)],
            null, ActorId);

    [Fact]
    public void Create_Should_SetActiveStatus()
    {
        var template = CreateEan13();

        template.Status.Should().Be(BarcodeTemplateStatus.Active);
        template.Symbology.Should().Be(BarcodeSymbology.Ean13);
    }

    [Fact]
    public void Create_Should_Throw_When_NameMissing()
    {
        var act = () => BarcodeTemplate.Create(TenantId, CompanyId, "", BarcodeSymbology.Ean13, "{Code}", [], null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BARCODE_TEMPLATE_NAME_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_NonGs1_And_NoFormatPattern()
    {
        var act = () => BarcodeTemplate.Create(TenantId, CompanyId, "Name", BarcodeSymbology.Code128, null, [], null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BARCODE_TEMPLATE_FORMAT_PATTERN_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_Gs1_And_NoElements()
    {
        var act = () => BarcodeTemplate.Create(TenantId, CompanyId, "Name", BarcodeSymbology.Gs1, null, [], null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BARCODE_TEMPLATE_GS1_ELEMENTS_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_Gs1_UnsupportedApplicationIdentifier()
    {
        var act = () => BarcodeTemplate.Create(
            TenantId, CompanyId, "Name", BarcodeSymbology.Gs1, null, [new Gs1ElementInput("99", "Unknown", 0)], null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "GS1_APPLICATION_IDENTIFIER_UNSUPPORTED");
    }

    [Fact]
    public void Create_Gs1_Should_PopulateElementsInOrder_WithCatalogMetadata()
    {
        var template = CreateGs1();

        var elements = template.Gs1Elements.OrderBy(e => e.Order).ToList();
        elements.Should().HaveCount(3);
        elements[0].ApplicationIdentifier.Should().Be("01");
        elements[0].IsFixedLength.Should().BeTrue();
        elements[0].FixedLength.Should().Be(14);
        elements[1].ApplicationIdentifier.Should().Be("10");
        elements[1].IsFixedLength.Should().BeFalse();
    }

    [Fact]
    public void Update_Should_ReplaceFormatPatternAndRemark()
    {
        var template = CreateEan13();

        template.Update("{NewCode}", [], "updated", ActorId);

        template.FormatPattern.Should().Be("{NewCode}");
        template.Remark.Should().Be("updated");
    }

    [Fact]
    public void Update_Gs1_Should_ReplaceElements()
    {
        var template = CreateGs1();

        template.Update(null, [new Gs1ElementInput("17", "ExpirationDate", 0)], null, ActorId);

        template.Gs1Elements.Should().ContainSingle(e => e.ApplicationIdentifier == "17");
    }

    [Fact]
    public void ActivateAndDeactivate_Should_ChangeStatus()
    {
        var template = CreateEan13();

        template.Deactivate(ActorId);
        template.Status.Should().Be(BarcodeTemplateStatus.Inactive);

        template.Activate(ActorId);
        template.Status.Should().Be(BarcodeTemplateStatus.Active);
    }

    [Fact]
    public void Delete_Should_MarkDeleted()
    {
        var template = CreateEan13();

        template.Delete(ActorId);

        template.IsDeleted.Should().BeTrue();
    }
}
