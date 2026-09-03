namespace ERP.Modules.Dashboard.Api.Contracts;

public sealed record CreateDashboardDefinitionRequest(
    string Code,
    string Name,
    string Category,
    string? Description,
    int? ColumnCount,
    int? RowHeightPx,
    int? GapPx,
    string? RequiredPermission);

public sealed record UpdateDashboardDefinitionRequest(
    string Name,
    string Category,
    string? Description,
    int? ColumnCount,
    int? RowHeightPx,
    int? GapPx,
    string? RequiredPermission);
