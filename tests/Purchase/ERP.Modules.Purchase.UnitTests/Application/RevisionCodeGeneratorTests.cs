using ERP.Modules.Purchase.Application.Common.Services;
using FluentAssertions;

namespace ERP.Modules.Purchase.UnitTests.Application;

public class RevisionCodeGeneratorTests
{
    [Theory]
    [InlineData("RFQ-000123", "RFQ-000123-R1")]
    [InlineData("RFQ-000123-R1", "RFQ-000123-R2")]
    [InlineData("RFQ-000123-R9", "RFQ-000123-R10")]
    [InlineData("SQ-000045", "SQ-000045-R1")]
    [InlineData("SQ-000045-R1", "SQ-000045-R2")]
    public void NextCode_Should_ComputeExpectedSuffix(string previousCode, string expected) =>
        RevisionCodeGenerator.NextCode(previousCode).Should().Be(expected);
}
