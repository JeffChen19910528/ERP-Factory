namespace ERP.Modules.Finance.Application.Closing.Dtos;

public sealed record YearEndClosingDto(
    Guid Id, Guid FiscalYearId, string ClosingType, string Status, string Reason, Guid? WorkflowInstanceId, string? RejectionReason,
    DateTimeOffset CreatedAt, Guid CreatedBy, DateTimeOffset? UpdatedAt, Guid? UpdatedBy);
