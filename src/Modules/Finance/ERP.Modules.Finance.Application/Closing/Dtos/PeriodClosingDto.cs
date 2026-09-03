namespace ERP.Modules.Finance.Application.Closing.Dtos;

public sealed record ClosingChecklistItemDto(Guid Id, string ItemType, string Result, string Detail, string? OverrideJustification);

public sealed record PeriodClosingDto(
    Guid Id, Guid FiscalPeriodId, Guid FiscalYearId, string ClosingType, string Status, string Reason, Guid? WorkflowInstanceId,
    string? RejectionReason, bool HasExceptions, IReadOnlyList<ClosingChecklistItemDto> Checklist, DateTimeOffset CreatedAt, Guid CreatedBy,
    DateTimeOffset? UpdatedAt, Guid? UpdatedBy);
