using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Finance.Application.ExchangeDifference.Queries.GetExchangeGainLoss;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Dashboard.Providers;

/// <summary>Financial Dashboard sprint - registers Exchange Difference's own existing Gain/Loss read
/// (GetExchangeGainLossQuery, unmodified). Requires "fiscalPeriodId" as a widget parameter.</summary>
public sealed class ExchangeGainLossReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.ExchangeGainLoss";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - Exchange Gain/Loss";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("CurrencyId", "Currency Id", "string"),
            new("RealizedGain", "Realized Gain", "decimal"),
            new("RealizedLoss", "Realized Loss", "decimal"),
            new("UnrealizedGain", "Unrealized Gain", "decimal"),
            new("UnrealizedLoss", "Unrealized Loss", "decimal"),
            new("IsTotalRow", "Is Total Row", "boolean")
        };

        var parameters = new List<ReportParameterDefinition>
        {
            new("fiscalPeriodId", ReportParameterType.String, Required: true, "The Fiscal Period to report Exchange Gain/Loss for.")
        };

        return Task.FromResult(new ReportProviderSchema(columns, parameters));
    }

    public async Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        if (!currentUser.HasPermission(FinancePermissionCodes.FinanceExchangeGainLossRead))
        {
            throw new UnauthorizedAccessException("The current user does not have permission to read Exchange Gain/Loss data.");
        }

        if (!parameters.TryGetValue("fiscalPeriodId", out var fiscalPeriodIdRaw) || !Guid.TryParse(fiscalPeriodIdRaw, out var fiscalPeriodId))
        {
            throw new ArgumentException("A valid fiscalPeriodId parameter is required.", nameof(parameters));
        }

        var result = await sender.Send(new GetExchangeGainLossQuery(fiscalPeriodId), cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        foreach (var byCurrency in result.ByCurrency)
        {
            rows.Add(new Dictionary<string, object?>
            {
                ["CurrencyId"] = byCurrency.CurrencyId,
                ["RealizedGain"] = byCurrency.RealizedGain,
                ["RealizedLoss"] = byCurrency.RealizedLoss,
                ["UnrealizedGain"] = byCurrency.UnrealizedGain,
                ["UnrealizedLoss"] = byCurrency.UnrealizedLoss,
                ["IsTotalRow"] = false
            });
        }

        rows.Add(new Dictionary<string, object?>
        {
            ["CurrencyId"] = null,
            ["RealizedGain"] = result.RealizedGain,
            ["RealizedLoss"] = result.RealizedLoss,
            ["UnrealizedGain"] = result.UnrealizedGain,
            ["UnrealizedLoss"] = result.UnrealizedLoss,
            ["IsTotalRow"] = true
        });

        var columns = new[] { "CurrencyId", "RealizedGain", "RealizedLoss", "UnrealizedGain", "UnrealizedLoss", "IsTotalRow" };
        return new ReportDataResult(columns, rows);
    }
}
