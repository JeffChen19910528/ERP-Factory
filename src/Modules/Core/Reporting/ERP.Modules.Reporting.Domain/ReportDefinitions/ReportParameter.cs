using ERP.SharedKernel.Domain;

namespace ERP.Modules.Reporting.Domain.ReportDefinitions;

/// <summary>
/// Owned child entity - one declared runtime parameter of a ReportDefinition. Its Name/DataType/Required
/// are validated at the Application layer against the owning IReportDataProvider's declared parameter
/// schema (Create/Update time), never trusted blindly - see ReportDefinitionsApplication's
/// ReportParameterSchemaValidator. Mirrors RuleEngine's RuleCondition owned-collection shape.
/// </summary>
public sealed class ReportParameter : Entity<Guid>
{
    public Guid ReportDefinitionId { get; private set; }

    public string Name { get; private set; } = null!;

    public ReportParameterType DataType { get; private set; }

    public bool Required { get; private set; }

    public string? DefaultValue { get; private set; }

    private ReportParameter()
    {
    }

    internal ReportParameter(Guid reportDefinitionId, string name, ReportParameterType dataType, bool required, string? defaultValue)
        : base(Guid.NewGuid())
    {
        ReportDefinitionId = reportDefinitionId;
        Name = name;
        DataType = dataType;
        Required = required;
        DefaultValue = defaultValue;
    }
}
