using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetCurrentFiscalPeriodStatus;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Dashboard.Providers;

/// <summary>Financial Dashboard sprint - registers the Company's own currently Open Fiscal Period
/// (GetCurrentFiscalPeriodStatusQuery). Returns zero rows when no Fiscal Period is currently Open.</summary>
public sealed class ClosingStatusReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.ClosingStatus";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - Closing Status";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("FiscalPeriodId", "Fiscal Period Id", "string"),
            new("FiscalYearId", "Fiscal Year Id", "string"),
            new("PeriodNumber", "Period Number", "number"),
            new("StartDate", "Start Date", "date"),
            new("EndDate", "End Date", "date"),
            new("Status", "Status", "string")
        };

        return Task.FromResult(new ReportProviderSchema(columns, []));
    }

    public async Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        if (!currentUser.HasPermission(FinancePermissionCodes.FinanceFiscalYearRead))
        {
            throw new UnauthorizedAccessException("The current user does not have permission to read Fiscal Year data.");
        }

        var status = await sender.Send(new GetCurrentFiscalPeriodStatusQuery(), cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        if (status is not null)
        {
            rows.Add(new Dictionary<string, object?>
            {
                ["FiscalPeriodId"] = status.FiscalPeriodId,
                ["FiscalYearId"] = status.FiscalYearId,
                ["PeriodNumber"] = status.PeriodNumber,
                ["StartDate"] = status.StartDate.ToDateTime(TimeOnly.MinValue),
                ["EndDate"] = status.EndDate.ToDateTime(TimeOnly.MinValue),
                ["Status"] = status.Status
            });
        }

        var columns = new[] { "FiscalPeriodId", "FiscalYearId", "PeriodNumber", "StartDate", "EndDate", "Status" };
        return new ReportDataResult(columns, rows);
    }
}
