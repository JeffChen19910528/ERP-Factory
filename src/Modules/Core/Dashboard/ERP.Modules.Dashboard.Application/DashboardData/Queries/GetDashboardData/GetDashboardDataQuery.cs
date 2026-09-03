using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Dashboard.Application.DashboardData.Dtos;
using ERP.Modules.Dashboard.Application.DashboardData.Services;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.Modules.Reporting.Application.Providers;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Dashboard.Application.DashboardData.Queries.GetDashboardData;

/// <summary>The runtime evaluation described in the Dashboard Framework brief: given a DashboardDefinition,
/// resolve every widget's IReportDataProvider (reused from Reporting Engine), run it, shape/aggregate the
/// result per the widget's WidgetType, and return one render-ready payload the frontend's DashboardRenderer
/// consumes directly - never a second, ad hoc per-module dashboard query.</summary>
public sealed record GetDashboardDataQuery(Guid DashboardDefinitionId) : IQuery<DashboardDataDto>;

public sealed class GetDashboardDataQueryHandler(
    IDashboardDefinitionRepository repository,
    IReportDataProviderRegistry providerRegistry,
    IDashboardEvaluationService evaluationService,
    ICurrentUserContext currentUser) : IRequestHandler<GetDashboardDataQuery, DashboardDataDto>
{
    public async Task<DashboardDataDto> Handle(GetDashboardDataQuery request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.DashboardDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(DashboardDefinition), request.DashboardDefinitionId);

        if (definition.Status != DashboardDefinitionStatus.Active)
        {
            throw new BusinessRuleViolationException("DASHBOARD_DEFINITION_NOT_ACTIVE", "Only an Active dashboard definition can be rendered.");
        }

        // Visibility gate beyond the base Dashboard.Definition.Read CRUD policy - see DashboardDefinition's
        // own XML doc for why this check lives here rather than only on the controller's [Authorize].
        if (!string.IsNullOrWhiteSpace(definition.RequiredPermission) && !currentUser.HasPermission(definition.RequiredPermission))
        {
            throw new UnauthorizedAccessException($"Rendering dashboard '{definition.Code}' requires permission '{definition.RequiredPermission}'.");
        }

        var widgetPayloads = new List<WidgetDataDto>();

        foreach (var widget in definition.Widgets.OrderBy(w => w.Row).ThenBy(w => w.Column))
        {
            widgetPayloads.Add(await EvaluateWidgetAsync(widget, cancellationToken));
        }

        return new DashboardDataDto(definition.Id, definition.Code, definition.Name, DateTimeOffset.UtcNow, widgetPayloads);
    }

    private async Task<WidgetDataDto> EvaluateWidgetAsync(DashboardWidget widget, CancellationToken cancellationToken)
    {
        try
        {
            var provider = providerRegistry.Get(widget.ProviderKey);
            var parameterValues = widget.ParameterValues.ToDictionary(p => p.Name, p => p.Value);
            var data = await provider.GetDataAsync(currentUser.TenantId, parameterValues, cancellationToken);

            KpiWidgetDataDto? kpi = null;
            ChartWidgetDataDto? chart = null;
            TableWidgetDataDto? table = null;

            switch (widget.WidgetType)
            {
                case WidgetType.KpiCard:
                    var value = evaluationService.EvaluateKpi(data, widget.ValueColumn!, widget.Aggregation!.Value);
                    decimal? priorValue = null;

                    if (widget.ComparePriorPeriod)
                    {
                        priorValue = await EvaluatePriorPeriodAsync(provider, widget, parameterValues, cancellationToken);
                    }

                    kpi = new KpiWidgetDataDto(value, priorValue, evaluationService.ComputeDeltaPercentage(value, priorValue));
                    break;

                case WidgetType.Chart:
                    var seriesColumns = widget.SeriesColumns
                        .OrderBy(s => s.Order)
                        .Select(s => (s.ColumnName, s.SeriesLabel))
                        .ToList();
                    chart = evaluationService.ShapeChart(data, widget.LabelColumn!, seriesColumns);
                    break;

                default:
                    table = evaluationService.ShapeTable(data);
                    break;
            }

            return ToDto(widget, kpi, chart, table, errorMessage: null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A single misconfigured/unavailable widget must not take down the whole dashboard render -
            // every other widget on the same dashboard still renders; this one surfaces its error inline.
            return ToDto(widget, null, null, null, ex.Message);
        }
    }

    /// <summary>
    /// Convention-based prior-period comparison: when the widget's parameter values declare a
    /// "fromDate"/"toDate" pair (the same convention Reporting's AuditLogReportDataProvider and this
    /// module's own ReportExecutionHistoryReportDataProvider both use), the immediately preceding period of
    /// equal length is re-queried and aggregated the same way. Documented as a convention, not a universal
    /// mechanism - a provider using different parameter names will render a KPI without a prior-period
    /// comparison, never an error.
    /// </summary>
    private async Task<decimal?> EvaluatePriorPeriodAsync(
        IReportDataProvider provider,
        DashboardWidget widget,
        IReadOnlyDictionary<string, string> parameterValues,
        CancellationToken cancellationToken)
    {
        if (!parameterValues.TryGetValue("fromDate", out var fromRaw) || !DateOnly.TryParse(fromRaw, out var fromDate)
            || !parameterValues.TryGetValue("toDate", out var toRaw) || !DateOnly.TryParse(toRaw, out var toDate))
        {
            return null;
        }

        var periodLength = toDate.DayNumber - fromDate.DayNumber;
        if (periodLength < 0)
        {
            return null;
        }

        var priorTo = fromDate.AddDays(-1);
        var priorFrom = priorTo.AddDays(-periodLength);

        var priorParameters = new Dictionary<string, string>(parameterValues)
        {
            ["fromDate"] = priorFrom.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            ["toDate"] = priorTo.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)
        };

        var priorData = await provider.GetDataAsync(currentUser.TenantId, priorParameters, cancellationToken);
        return evaluationService.EvaluateKpi(priorData, widget.ValueColumn!, widget.Aggregation!.Value);
    }

    private static WidgetDataDto ToDto(
        DashboardWidget widget,
        KpiWidgetDataDto? kpi,
        ChartWidgetDataDto? chart,
        TableWidgetDataDto? table,
        string? errorMessage) => new(
        widget.Id,
        widget.WidgetType.ToString(),
        widget.Title,
        widget.Row,
        widget.Column,
        widget.Width,
        widget.Height,
        widget.RefreshIntervalSeconds,
        widget.DrillDownTargetType.ToString(),
        widget.DrillDownTargetId,
        kpi,
        chart,
        table,
        errorMessage);
}
