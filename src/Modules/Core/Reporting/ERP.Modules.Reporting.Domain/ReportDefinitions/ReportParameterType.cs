namespace ERP.Modules.Reporting.Domain.ReportDefinitions;

/// <summary>
/// Closed, fixed set of parameter data types a report definition's declared parameters may use.
/// Values are always transported as strings (matching RuleEngine's RuleCondition.Value convention) and
/// parsed according to this type by the owning IReportDataProvider - there is no dynamic typing.
/// </summary>
public enum ReportParameterType
{
    String = 0,
    Number = 1,
    Date = 2,
    Boolean = 3
}
