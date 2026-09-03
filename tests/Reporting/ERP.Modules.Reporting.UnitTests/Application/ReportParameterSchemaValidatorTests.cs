using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Reporting.UnitTests.Application;

public class ReportParameterSchemaValidatorTests
{
    private static readonly ReportProviderSchema Schema = new(
        [new ReportColumnDefinition("ActorName", "Actor", "string")],
        [
            new ReportParameterDefinition("entityName", ReportParameterType.String, Required: false, "Entity type"),
            new ReportParameterDefinition("fromDate", ReportParameterType.Date, Required: true, "From date")
        ]);

    [Fact]
    public void Validate_Should_Throw_When_ParameterNotInSchema()
    {
        var declared = new List<(string, ReportParameterType, bool, string?)> { ("unknownParam", ReportParameterType.String, false, null) };

        var act = () => ReportParameterSchemaValidator.Validate(Schema, declared);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REPORT_PARAMETER_UNKNOWN");
    }

    [Fact]
    public void Validate_Should_Throw_When_TypeMismatch()
    {
        var declared = new List<(string, ReportParameterType, bool, string?)> { ("entityName", ReportParameterType.Number, false, null), ("fromDate", ReportParameterType.Date, true, null) };

        var act = () => ReportParameterSchemaValidator.Validate(Schema, declared);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REPORT_PARAMETER_TYPE_MISMATCH");
    }

    [Fact]
    public void Validate_Should_Throw_When_RequiredParameterMissing()
    {
        var declared = new List<(string, ReportParameterType, bool, string?)> { ("entityName", ReportParameterType.String, false, null) };

        var act = () => ReportParameterSchemaValidator.Validate(Schema, declared);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REPORT_PARAMETER_REQUIRED_MISSING");
    }

    [Fact]
    public void Validate_Should_Succeed_When_AllDeclaredParametersMatchSchema()
    {
        var declared = new List<(string, ReportParameterType, bool, string?)>
        {
            ("entityName", ReportParameterType.String, false, null),
            ("fromDate", ReportParameterType.Date, true, null)
        };

        var act = () => ReportParameterSchemaValidator.Validate(Schema, declared);

        act.Should().NotThrow();
    }

    [Fact]
    public void ValidateRuntimeValues_Should_Throw_When_RequiredValueMissing()
    {
        var act = () => ReportParameterSchemaValidator.ValidateRuntimeValues(Schema, new Dictionary<string, string>());

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REPORT_EXECUTION_PARAMETER_REQUIRED_MISSING");
    }

    [Fact]
    public void ValidateRuntimeValues_Should_Throw_When_ValueNotParseableAsDeclaredType()
    {
        var values = new Dictionary<string, string> { ["fromDate"] = "not-a-date" };

        var act = () => ReportParameterSchemaValidator.ValidateRuntimeValues(Schema, values);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "REPORT_EXECUTION_PARAMETER_INVALID");
    }

    [Fact]
    public void ValidateRuntimeValues_Should_Succeed_When_ValuesValid()
    {
        var values = new Dictionary<string, string> { ["fromDate"] = "2026-01-01", ["entityName"] = "AuditLog" };

        var act = () => ReportParameterSchemaValidator.ValidateRuntimeValues(Schema, values);

        act.Should().NotThrow();
    }
}
