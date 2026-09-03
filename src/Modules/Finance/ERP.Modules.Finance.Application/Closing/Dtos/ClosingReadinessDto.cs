namespace ERP.Modules.Finance.Application.Closing.Dtos;

/// <summary>The read-only preview shape returned by RunClosingReadinessQuery - never persisted (Lifecycle -
/// Draft, docs/specifications/usecases/finance/FinancialClosing.md).</summary>
public sealed record ClosingReadinessItemDto(string ItemType, string Result, string Detail);

public sealed record ClosingReadinessDto(Guid FiscalPeriodId, IReadOnlyList<ClosingReadinessItemDto> Checklist);
