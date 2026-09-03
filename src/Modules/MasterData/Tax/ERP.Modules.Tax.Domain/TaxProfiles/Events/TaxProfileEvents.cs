using ERP.SharedKernel.Domain;

namespace ERP.Modules.Tax.Domain.TaxProfiles.Events;

public sealed record TaxProfileCreated(Guid TaxProfileId, Guid TenantId, Guid CompanyId, string Code, string Name) : DomainEvent;

public sealed record TaxProfileUpdated(Guid TaxProfileId) : DomainEvent;

public sealed record TaxProfileActivated(Guid TaxProfileId) : DomainEvent;

public sealed record TaxProfileDeactivated(Guid TaxProfileId) : DomainEvent;

public sealed record TaxProfileArchived(Guid TaxProfileId) : DomainEvent;

public sealed record TaxRateAdded(Guid TaxProfileId, decimal Rate, DateOnly EffectiveDate) : DomainEvent;
