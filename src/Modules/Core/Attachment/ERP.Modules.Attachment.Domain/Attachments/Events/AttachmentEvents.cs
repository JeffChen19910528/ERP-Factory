using ERP.SharedKernel.Domain;

namespace ERP.Modules.Attachment.Domain.Attachments.Events;

public sealed record AttachmentUploaded(Guid AttachmentId, Guid TenantId, Guid CompanyId, string EntityType, Guid EntityId, string FileName) : DomainEvent;

public sealed record AttachmentVersionAdded(Guid AttachmentId, Guid TenantId, Guid CompanyId, int VersionNumber, string FileName) : DomainEvent;

public sealed record AttachmentDeleted(Guid AttachmentId, Guid TenantId, Guid CompanyId, string EntityType, Guid EntityId) : DomainEvent;
