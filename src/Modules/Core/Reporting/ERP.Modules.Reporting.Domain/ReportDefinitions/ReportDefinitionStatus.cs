namespace ERP.Modules.Reporting.Domain.ReportDefinitions;

/// <summary>Standard Draft -> Active <-> Inactive -> Archived lifecycle, matching RuleEngine's RuleDefinitionStatus.</summary>
public enum ReportDefinitionStatus
{
    Draft = 0,
    Active = 1,
    Inactive = 2,
    Archived = 3
}
