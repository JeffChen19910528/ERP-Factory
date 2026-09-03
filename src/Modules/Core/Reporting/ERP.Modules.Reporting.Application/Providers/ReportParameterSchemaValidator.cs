using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Reporting.Application.Providers;

/// <summary>
/// Validates a ReportDefinition's declared parameters against its provider's published schema at
/// Create/Update time - a report definition's parameters are never trusted blindly (task brief:
/// "validated against the provider's declared parameter schema at Create/Update time, not blindly
/// trusted"). This is a pure Application-layer concern (Domain must not depend on the provider registry).
/// </summary>
public static class ReportParameterSchemaValidator
{
    public static void Validate(
        ReportProviderSchema schema,
        IReadOnlyCollection<(string Name, ReportParameterType DataType, bool Required, string? DefaultValue)> declaredParameters)
    {
        var schemaByName = schema.Parameters.ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);

        foreach (var declared in declaredParameters)
        {
            if (!schemaByName.TryGetValue(declared.Name, out var schemaParameter))
            {
                throw new BusinessRuleViolationException(
                    "REPORT_PARAMETER_UNKNOWN",
                    $"'{declared.Name}' is not a parameter accepted by this report's data provider.");
            }

            if (schemaParameter.DataType != declared.DataType)
            {
                throw new BusinessRuleViolationException(
                    "REPORT_PARAMETER_TYPE_MISMATCH",
                    $"Parameter '{declared.Name}' must be of type {schemaParameter.DataType}, as declared by the data provider.");
            }
        }

        var missingRequired = schema.Parameters
            .Where(p => p.Required)
            .Where(p => declaredParameters.All(d => !string.Equals(d.Name, p.Name, StringComparison.OrdinalIgnoreCase)))
            .Select(p => p.Name)
            .ToList();

        if (missingRequired.Count > 0)
        {
            throw new BusinessRuleViolationException(
                "REPORT_PARAMETER_REQUIRED_MISSING",
                $"The data provider requires the following parameters to be declared: {string.Join(", ", missingRequired)}.");
        }
    }

    /// <summary>Validates the resolved runtime parameter values (name/value pairs) supplied to a run against the provider schema - required parameters must be present and value-parseable per DataType.</summary>
    public static void ValidateRuntimeValues(ReportProviderSchema schema, IReadOnlyDictionary<string, string> values)
    {
        foreach (var parameter in schema.Parameters)
        {
            var hasValue = values.TryGetValue(parameter.Name, out var value) && !string.IsNullOrWhiteSpace(value);

            if (parameter.Required && !hasValue)
            {
                throw new BusinessRuleViolationException("REPORT_EXECUTION_PARAMETER_REQUIRED_MISSING", $"Parameter '{parameter.Name}' is required to run this report.");
            }

            if (!hasValue)
            {
                continue;
            }

            var isValid = parameter.DataType switch
            {
                ReportParameterType.Number => decimal.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out _),
                ReportParameterType.Date => DateOnly.TryParse(value, System.Globalization.CultureInfo.InvariantCulture, out _),
                ReportParameterType.Boolean => bool.TryParse(value, out _),
                _ => true
            };

            if (!isValid)
            {
                throw new BusinessRuleViolationException("REPORT_EXECUTION_PARAMETER_INVALID", $"Parameter '{parameter.Name}' is not a valid {parameter.DataType} value.");
            }
        }
    }
}
