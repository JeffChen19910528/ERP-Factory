using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.ExchangeDifference.Events;

public sealed record RevaluationRunCreated(
    Guid RevaluationRunId, Guid TenantId, Guid CompanyId, string RunNumber, ExchangeDifferenceType DifferenceType) : DomainEvent;

public sealed record RevaluationRunSubmitted(Guid RevaluationRunId) : DomainEvent;

public sealed record RevaluationRunPosted(
    Guid RevaluationRunId, Guid VoucherId, decimal TotalExchangeGain, decimal TotalExchangeLoss) : DomainEvent;

public sealed record RevaluationRunRejected(Guid RevaluationRunId, string Reason) : DomainEvent;

public sealed record RevaluationRunReversed(Guid RevaluationRunId, Guid ReversalVoucherId, string Reason) : DomainEvent;
