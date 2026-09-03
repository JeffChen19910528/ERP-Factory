using ClosingType = global::ERP.Modules.Finance.Domain.Closing.ClosingType;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreatePeriodClosingRequest(Guid FiscalPeriodId, ClosingType ClosingType, string Reason);

public sealed record ChecklistOverrideRequest(Guid ChecklistItemId, string OverrideJustification);

public sealed record SubmitPeriodClosingRequest(IReadOnlyList<ChecklistOverrideRequest>? Overrides);

public sealed record CreateYearEndClosingRequest(Guid FiscalYearId, ClosingType ClosingType, string Reason);
