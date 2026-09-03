using ERP.Modules.Finance.Application.Closing.Dtos;
using ERP.Modules.Finance.Application.Closing.Services;
using PeriodClosingAggregate = global::ERP.Modules.Finance.Domain.Closing.PeriodClosing;
using YearEndClosingAggregate = global::ERP.Modules.Finance.Domain.Closing.YearEndClosing;

namespace ERP.Modules.Finance.Application.Closing.Mapping;

public static class ClosingMapping
{
    public static PeriodClosingDto ToDto(this PeriodClosingAggregate periodClosing) =>
        new(
            periodClosing.Id, periodClosing.FiscalPeriodId, periodClosing.FiscalYearId, periodClosing.ClosingType.ToString(),
            periodClosing.Status.ToString(), periodClosing.Reason, periodClosing.WorkflowInstanceId, periodClosing.RejectionReason,
            periodClosing.HasExceptions,
            periodClosing.Checklist
                .Select(i => new ClosingChecklistItemDto(i.Id, i.ItemType.ToString(), i.Result.ToString(), i.Detail, i.OverrideJustification))
                .ToList(),
            periodClosing.CreatedAt, periodClosing.CreatedBy, periodClosing.UpdatedAt, periodClosing.UpdatedBy);

    public static YearEndClosingDto ToDto(this YearEndClosingAggregate yearEndClosing) =>
        new(
            yearEndClosing.Id, yearEndClosing.FiscalYearId, yearEndClosing.ClosingType.ToString(), yearEndClosing.Status.ToString(),
            yearEndClosing.Reason, yearEndClosing.WorkflowInstanceId, yearEndClosing.RejectionReason, yearEndClosing.CreatedAt,
            yearEndClosing.CreatedBy, yearEndClosing.UpdatedAt, yearEndClosing.UpdatedBy);

    public static ClosingReadinessDto ToReadinessDto(this IReadOnlyList<ClosingChecklistItemResult> items, Guid fiscalPeriodId) =>
        new(fiscalPeriodId, items.Select(i => new ClosingReadinessItemDto(i.ItemType.ToString(), i.Result.ToString(), i.Detail)).ToList());
}
