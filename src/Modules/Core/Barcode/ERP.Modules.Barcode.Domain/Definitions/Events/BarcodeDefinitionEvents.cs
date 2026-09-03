using ERP.SharedKernel.Domain;

namespace ERP.Modules.Barcode.Domain.Definitions.Events;

public sealed record BarcodeDefinitionCreated(Guid BarcodeDefinitionId, Guid TenantId, Guid CompanyId, string EntityType, Guid BarcodeTemplateId, bool IsDefault) : DomainEvent;

public sealed record BarcodeDefinitionDefaultChanged(Guid BarcodeDefinitionId, bool IsDefault) : DomainEvent;

public sealed record BarcodeDefinitionDeleted(Guid BarcodeDefinitionId) : DomainEvent;
