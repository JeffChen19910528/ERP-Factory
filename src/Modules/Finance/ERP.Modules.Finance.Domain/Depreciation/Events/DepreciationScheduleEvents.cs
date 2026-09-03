using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.Depreciation.Events;

public sealed record DepreciationScheduleCreated(Guid DepreciationScheduleId, Guid TenantId, Guid CompanyId, Guid FixedAssetId, DepreciationMethod Method)
    : DomainEvent;

public sealed record DepreciationSchedulePeriodPosted(Guid DepreciationScheduleId, Guid PeriodId, Guid DepreciationRunId, Guid VoucherId, decimal Amount)
    : DomainEvent;

public sealed record DepreciationSchedulePeriodReversed(Guid DepreciationScheduleId, Guid PeriodId) : DomainEvent;

public sealed record DepreciationScheduleSuspended(Guid DepreciationScheduleId) : DomainEvent;

public sealed record DepreciationScheduleResumed(Guid DepreciationScheduleId) : DomainEvent;

public sealed record DepreciationScheduleFullyDepreciated(Guid DepreciationScheduleId) : DomainEvent;

public sealed record DepreciationScheduleSuperseded(Guid DepreciationScheduleId) : DomainEvent;

public sealed record DepreciationScheduleAdjustmentAdded(Guid DepreciationScheduleId, Guid PeriodId, decimal Amount, string Reason) : DomainEvent;
