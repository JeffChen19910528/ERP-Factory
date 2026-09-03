using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Dashboard.Providers.Internal;
using ERP.Modules.Finance.Application.Vouchers.Queries.SearchVouchers;
using ERP.Modules.Reporting.Application.Providers;
using ERP.Modules.Reporting.Domain.ReportDefinitions;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Finance.Application.Dashboard.Providers;

/// <summary>Financial Dashboard sprint - registers a "Recent Activity" feed over Voucher's own existing
/// Search read (SearchVouchersQuery, unmodified), the most recently created 50 Vouchers for the Company, no
/// filters. Never a write surface - purely a bounded read of already-posted/pending Voucher headers.</summary>
public sealed class RecentActivityReportDataProvider(ISender sender, ICurrentUserContext currentUser) : IReportDataProvider
{
    public const string Key = "Finance.RecentActivity";

    public string ProviderKey => Key;

    public string DisplayName => "Finance - Recent Activity";

    public Task<ReportProviderSchema> GetSchemaAsync(CancellationToken cancellationToken = default)
    {
        var columns = new List<ReportColumnDefinition>
        {
            new("VoucherId", "Voucher Id", "string"),
            new("VoucherNumber", "Voucher Number", "string"),
            new("VoucherType", "Voucher Type", "string"),
            new("PostingDate", "Posting Date", "date"),
            new("Description", "Description", "string"),
            new("Status", "Status", "string"),
            new("TotalDebit", "Total Debit", "decimal"),
            new("TotalCredit", "Total Credit", "decimal")
        };

        return Task.FromResult(new ReportProviderSchema(columns, []));
    }

    public async Task<ReportDataResult> GetDataAsync(Guid tenantId, IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken = default)
    {
        if (!currentUser.HasPermission(FinancePermissionCodes.FinanceVoucherRead))
        {
            throw new UnauthorizedAccessException("The current user does not have permission to read Voucher data.");
        }

        var companyId = currentUser.RequireCompanyId();

        var pageResult = await sender.Send(
            new SearchVouchersQuery(
                companyId, new PagedQueryParameters { Page = 1, PageSize = 50, Sort = "PostingDate", Descending = true }, null, null, null),
            cancellationToken);

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        foreach (var voucher in pageResult.Items)
        {
            rows.Add(new Dictionary<string, object?>
            {
                ["VoucherId"] = voucher.Id,
                ["VoucherNumber"] = voucher.VoucherNumber,
                ["VoucherType"] = voucher.VoucherType,
                ["PostingDate"] = voucher.PostingDate.ToDateTime(TimeOnly.MinValue),
                ["Description"] = voucher.Description,
                ["Status"] = voucher.Status,
                ["TotalDebit"] = voucher.TotalDebit,
                ["TotalCredit"] = voucher.TotalCredit
            });
        }

        var columns = new[] { "VoucherId", "VoucherNumber", "VoucherType", "PostingDate", "Description", "Status", "TotalDebit", "TotalCredit" };
        return new ReportDataResult(columns, rows);
    }
}
