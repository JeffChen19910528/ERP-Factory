using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.FixedAssets.Events;

public sealed record FixedAssetCreated(Guid FixedAssetId, Guid TenantId, Guid CompanyId, string AssetNumber, Guid AssetCategoryId) : DomainEvent;

public sealed record FixedAssetAcquired(Guid FixedAssetId, decimal AcquisitionCost) : DomainEvent;

public sealed record FixedAssetAdditionalCostAdded(Guid FixedAssetId, decimal Amount, decimal AdditionalCost) : DomainEvent;

public sealed record FixedAssetCapitalizationSubmitted(Guid FixedAssetId) : DomainEvent;

public sealed record FixedAssetWorkflowInstanceAttached(Guid FixedAssetId, Guid WorkflowInstanceId) : DomainEvent;

public sealed record FixedAssetCapitalized(Guid FixedAssetId, Guid VoucherId, decimal CapitalizedCost) : DomainEvent;

public sealed record FixedAssetCapitalizationRejected(Guid FixedAssetId, string Reason) : DomainEvent;

public sealed record FixedAssetTransferred(Guid FixedAssetId) : DomainEvent;

public sealed record FixedAssetRevalued(Guid FixedAssetId, decimal NewValue) : DomainEvent;

public sealed record FixedAssetDisposalSubmitted(Guid FixedAssetId, DisposalKind DisposalKind) : DomainEvent;

public sealed record FixedAssetDisposed(Guid FixedAssetId, Guid VoucherId) : DomainEvent;

public sealed record FixedAssetRetired(Guid FixedAssetId, Guid VoucherId) : DomainEvent;

public sealed record FixedAssetDisposalRejected(Guid FixedAssetId, string Reason) : DomainEvent;
