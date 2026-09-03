using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.FixedAssets.Events;

public sealed record AssetCategoryCreated(Guid AssetCategoryId, Guid TenantId, Guid CompanyId, string CategoryCode, Guid AssetAccountId) : DomainEvent;

public sealed record AssetCategoryUpdated(Guid AssetCategoryId) : DomainEvent;

public sealed record AssetCategoryActivated(Guid AssetCategoryId) : DomainEvent;

public sealed record AssetCategoryDeactivated(Guid AssetCategoryId) : DomainEvent;
