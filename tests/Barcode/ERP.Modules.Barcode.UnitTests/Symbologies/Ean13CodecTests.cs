using ERP.Modules.Barcode.Domain.Symbologies;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Barcode.UnitTests.Symbologies;

public class Ean13CodecTests
{
    [Theory]
    [InlineData("400638133393", "4006381333931")]
    [InlineData("590123412345", "5901234123457")]
    public void Generate_Should_ComputeCorrectCheckDigit_From12Digits(string payload, string expected)
    {
        var result = Ean13Codec.Generate(payload);

        result.Should().Be(expected);
    }

    [Fact]
    public void Generate_Should_AcceptValid13DigitValue_Unchanged()
    {
        var result = Ean13Codec.Generate("4006381333931");

        result.Should().Be("4006381333931");
    }

    [Fact]
    public void Generate_Should_Throw_When_13DigitCheckDigitWrong()
    {
        var act = () => Ean13Codec.Generate("4006381333939");

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "EAN13_CHECK_DIGIT_MISMATCH");
    }

    [Fact]
    public void Generate_Should_Throw_When_WrongLength()
    {
        var act = () => Ean13Codec.Generate("123");

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "EAN13_PAYLOAD_INVALID_LENGTH");
    }

    [Fact]
    public void Generate_Should_Throw_When_NonNumeric()
    {
        var act = () => Ean13Codec.Generate("40063813339X");

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "EAN13_PAYLOAD_NOT_NUMERIC");
    }

    [Fact]
    public void Validate_Should_ReturnValid_ForCorrectValue()
    {
        var result = Ean13Codec.Validate("4006381333931");

        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_Should_ReturnInvalid_ForWrongCheckDigit()
    {
        var result = Ean13Codec.Validate("4006381333930");

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain("EAN13_CHECK_DIGIT_MISMATCH");
    }

    [Fact]
    public void Validate_Should_ReturnInvalid_ForWrongLength()
    {
        var result = Ean13Codec.Validate("123");

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain("EAN13_PAYLOAD_INVALID_LENGTH");
    }
}
