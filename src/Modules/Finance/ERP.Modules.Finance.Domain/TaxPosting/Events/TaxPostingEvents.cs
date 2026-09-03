using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.TaxPosting.Events;

public sealed record TaxAccountMappingCreated(Guid TaxAccountMappingId, Guid TenantId, Guid CompanyId, Guid TaxProfileId, TaxDirection Direction)
    : DomainEvent;

public sealed record TaxPostingCreated(
    Guid TaxPostingId, Guid TenantId, Guid CompanyId, string PostingNumber, TaxDirection Direction, string SourceReferenceType,
    Guid SourceReferenceId) : DomainEvent;

public sealed record TaxPostingPosted(Guid TaxPostingId, Guid VoucherId, decimal TaxAmount) : DomainEvent;

public sealed record TaxPostingSkipped(Guid TaxPostingId, string Reason) : DomainEvent;

public sealed record TaxPostingReversed(Guid TaxPostingId, Guid ReversalVoucherId, string Reason) : DomainEvent;

public sealed record TaxSettlementCreated(Guid TaxSettlementId, Guid TenantId, Guid CompanyId, string SettlementNumber, Guid FiscalPeriodId)
    : DomainEvent;

public sealed record TaxSettlementSettled(Guid TaxSettlementId, Guid VoucherId, decimal NetAmount) : DomainEvent;

public sealed record TaxSettlementReversed(Guid TaxSettlementId, Guid ReversalVoucherId, string Reason) : DomainEvent;
