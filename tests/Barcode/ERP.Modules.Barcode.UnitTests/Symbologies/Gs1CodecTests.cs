using ERP.Modules.Barcode.Domain.Symbologies;
using ERP.Modules.Barcode.Domain.Templates;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Barcode.UnitTests.Symbologies;

public class Gs1CodecTests
{
    private static List<Gs1ElementDefinitionTestDouble> BuildElements() =>
    [
        new("01", "GTIN", 0, true, 14),
        new("10", "BatchOrLot", 1, false, 20),
        new("21", "SerialNumber", 2, false, 20)
    ];

    [Fact]
    public void Compose_Should_PlaceGroupSeparator_OnlyAfterVariableLengthField_NotLastElement()
    {
        var elements = BuildElements();
        var values = new Dictionary<string, string>
        {
            ["GTIN"] = "00012345678905",
            ["BatchOrLot"] = "B100",
            ["SerialNumber"] = "SN1"
        };

        var composed = Compose(elements, values);

        composed.RawValue.Should().Be("0100012345678905" + "10B100" + Gs1Codec.GroupSeparator + "21SN1");
        composed.DisplayValue.Should().Be("(01)00012345678905(10)B100<GS>(21)SN1");
    }

    [Fact]
    public void Compose_Should_Omit_UnsuppliedFields()
    {
        var elements = BuildElements();
        var values = new Dictionary<string, string> { ["GTIN"] = "00012345678905" };

        var composed = Compose(elements, values);

        composed.RawValue.Should().Be("0100012345678905");
    }

    [Fact]
    public void Parse_Should_RoundTrip_FixedAndVariableLengthFields()
    {
        var raw = "0100012345678905" + "10B100" + Gs1Codec.GroupSeparator + "21SN1";

        var parsed = Gs1Codec.Parse(raw);

        parsed.IsValid.Should().BeTrue();
        parsed.Fields["GTIN"].Should().Be("00012345678905");
        parsed.Fields["BatchOrLot"].Should().Be("B100");
        parsed.Fields["SerialNumber"].Should().Be("SN1");
    }

    [Fact]
    public void Parse_Should_Throw_When_ApplicationIdentifierUnsupported()
    {
        var act = () => Gs1Codec.Parse("99ABC");

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "GS1_APPLICATION_IDENTIFIER_UNSUPPORTED");
    }

    // Test double mirroring Gs1ElementDefinition's public shape via the real BarcodeTemplate factory,
    // since Gs1ElementDefinition's own constructor is internal to the Domain assembly.
    private sealed record Gs1ElementDefinitionTestDouble(string ApplicationIdentifier, string FieldName, int Order, bool IsFixedLength, int? FixedLength);

    private static Gs1ComposedValue Compose(List<Gs1ElementDefinitionTestDouble> elements, IReadOnlyDictionary<string, string> values)
    {
        var template = BarcodeTemplate.Create(
            Guid.NewGuid(), Guid.NewGuid(), "Test GS1", BarcodeSymbology.Gs1, null,
            elements.Select(e => new Gs1ElementInput(e.ApplicationIdentifier, e.FieldName, e.Order)).ToArray(), null, Guid.NewGuid());

        return Gs1Codec.Compose(template.Gs1Elements, values);
    }
}
