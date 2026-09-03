namespace ERP.Modules.Dashboard.Domain.DashboardDefinitions;

/// <summary>
/// Value object describing the dashboard-wide grid the widgets are placed into (column count, row height,
/// gap) - persisted as a single JSON column, the same "JSON allowed only for Configuration/Metadata"
/// exception Reporting Engine's ReportTemplate already used (database-standard.md).
///
/// Design decision: per-widget position/size (row/col/width/height) is NOT duplicated inside this JSON
/// blob keyed by widget id. It instead lives as normalized columns directly on DashboardWidget (see
/// DashboardWidget.Row/Column/Width/Height below), the same entity RepositionDashboardWidgetCommand
/// mutates. Storing the same position twice (once here, once on the widget) would create a consistency
/// hazard with no offsetting benefit - DashboardLayout is reserved for dashboard-wide grid configuration
/// that has no natural per-row home, matching FUNCTIONS.md's "Dashboard Layouts" requirement without
/// over-engineering a second, redundant position store.
/// </summary>
public sealed class DashboardLayout
{
    public int ColumnCount { get; private set; }

    public int RowHeightPx { get; private set; }

    public int GapPx { get; private set; }

    private DashboardLayout()
    {
    }

    public DashboardLayout(int columnCount, int rowHeightPx, int gapPx)
    {
        ColumnCount = columnCount <= 0 ? 12 : columnCount;
        RowHeightPx = rowHeightPx <= 0 ? 96 : rowHeightPx;
        GapPx = gapPx < 0 ? 8 : gapPx;
    }

    public static DashboardLayout Default() => new(columnCount: 12, rowHeightPx: 96, gapPx: 8);
}
