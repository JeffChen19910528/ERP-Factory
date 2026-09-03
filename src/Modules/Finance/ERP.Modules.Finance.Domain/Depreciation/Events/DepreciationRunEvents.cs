using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.Depreciation.Events;

public sealed record DepreciationRunPreviewed(Guid DepreciationRunId, Guid TenantId, Guid CompanyId, string RunNumber) : DomainEvent;

public sealed record DepreciationRunSubmitted(Guid DepreciationRunId) : DomainEvent;

public sealed record DepreciationRunPosted(Guid DepreciationRunId, Guid VoucherId) : DomainEvent;

public sealed record DepreciationRunRejected(Guid DepreciationRunId, string Reason) : DomainEvent;

public sealed record DepreciationRunReversed(Guid DepreciationRunId) : DomainEvent;
