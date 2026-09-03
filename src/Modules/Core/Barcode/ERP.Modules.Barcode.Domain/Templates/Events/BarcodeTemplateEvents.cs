using ERP.SharedKernel.Domain;

namespace ERP.Modules.Barcode.Domain.Templates.Events;

public sealed record BarcodeTemplateCreated(Guid BarcodeTemplateId, Guid TenantId, Guid CompanyId, BarcodeSymbology Symbology) : DomainEvent;

public sealed record BarcodeTemplateUpdated(Guid BarcodeTemplateId) : DomainEvent;

public sealed record BarcodeTemplateStatusChanged(Guid BarcodeTemplateId, BarcodeTemplateStatus NewStatus) : DomainEvent;

public sealed record BarcodeTemplateDeleted(Guid BarcodeTemplateId) : DomainEvent;
