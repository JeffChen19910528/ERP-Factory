using ERP.Modules.Reporting.Domain.ReportDefinitions;

namespace ERP.Modules.Reporting.Application.Providers;

/// <summary>One column a provider can return, declared up front so a ReportTemplate's columns can be validated against it.</summary>
public sealed record ReportColumnDefinition(string Name, string DisplayLabel, string DataType);

/// <summary>One parameter a provider accepts, declared up front so a ReportDefinition's ReportParameters can be validated against it at Create/Update time.</summary>
public sealed record ReportParameterDefinition(string Name, ReportParameterType DataType, bool Required, string? Description);

/// <summary>The full schema a provider publishes: which columns it can return and which parameters it accepts.</summary>
public sealed record ReportProviderSchema(IReadOnlyList<ReportColumnDefinition> Columns, IReadOnlyList<ReportParameterDefinition> Parameters);
