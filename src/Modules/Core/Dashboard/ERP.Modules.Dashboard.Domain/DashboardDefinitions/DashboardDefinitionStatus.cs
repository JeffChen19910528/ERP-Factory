namespace ERP.Modules.Dashboard.Domain.DashboardDefinitions;

/// <summary>Standard Draft -> Active <-> Inactive -> Archived lifecycle, matching Reporting's ReportDefinitionStatus / RuleEngine's RuleDefinitionStatus.</summary>
public enum DashboardDefinitionStatus
{
    Draft = 0,
    Active = 1,
    Inactive = 2,
    Archived = 3
}
