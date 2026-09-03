using ERP.Modules.Attachment.Domain.Attachments.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Attachment.Domain.Attachments;

/// <summary>
/// Aggregate Root - platform-wide file attachment. EntityType is a plain string discriminator
/// (e.g. "Purchase.Rfq", "Sales.SalesOrder", "MasterData.Customer", "MasterData.Supplier") paired with
/// EntityId, mirroring the plain-Guid cross-aggregate reference convention already used elsewhere
/// (e.g. SalesOrder.CustomerId) - this module never takes a compile-time dependency on any consuming
/// module, so new modules adopt it without changing this aggregate (module-boundary-standard.md).
/// </summary>
public sealed class AttachmentFile : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<AttachmentVersion> _versions = [];

    public string EntityType { get; private set; } = null!;

    public Guid EntityId { get; private set; }

    public string FileName { get; private set; } = null!;

    public string? Description { get; private set; }

    public int CurrentVersionNumber { get; private set; }

    public IReadOnlyCollection<AttachmentVersion> Versions => _versions.AsReadOnly();

    public AttachmentVersion CurrentVersion => _versions.Single(v => v.VersionNumber == CurrentVersionNumber);

    private AttachmentFile()
    {
    }

    private AttachmentFile(
        Guid id,
        Guid tenantId,
        Guid companyId,
        string entityType,
        Guid entityId,
        string fileName,
        string? description,
        Guid uploadedBy)
        : base(id, tenantId, companyId)
    {
        EntityType = entityType;
        EntityId = entityId;
        FileName = fileName;
        Description = description;
        MarkCreated(uploadedBy);
    }

    public static AttachmentFile Upload(
        Guid id,
        Guid tenantId,
        Guid companyId,
        string entityType,
        Guid entityId,
        string fileName,
        string? description,
        string storageReference,
        string contentType,
        long sizeBytes,
        string contentHash,
        Guid uploadedBy,
        DateTimeOffset uploadedAt)
    {
        if (string.IsNullOrWhiteSpace(entityType))
        {
            throw new DomainException("ATTACHMENT_ENTITY_TYPE_REQUIRED", "An attachment must target an entity type.");
        }

        if (entityId == Guid.Empty)
        {
            throw new DomainException("ATTACHMENT_ENTITY_ID_REQUIRED", "An attachment must target a specific entity id.");
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new DomainException("ATTACHMENT_FILE_NAME_REQUIRED", "An attachment must have a file name.");
        }

        if (sizeBytes <= 0)
        {
            throw new DomainException("ATTACHMENT_CONTENT_REQUIRED", "An attachment must have non-empty content.");
        }

        var attachment = new AttachmentFile(id, tenantId, companyId, entityType, entityId, fileName, description, uploadedBy);
        var version = new AttachmentVersion(id, 1, storageReference, fileName, contentType, sizeBytes, contentHash, uploadedBy, uploadedAt);
        attachment._versions.Add(version);
        attachment.CurrentVersionNumber = 1;

        attachment.RaiseDomainEvent(new AttachmentUploaded(attachment.Id, attachment.TenantId, attachment.CompanyId, entityType, entityId, fileName));
        return attachment;
    }

    /// <summary>Adds a new immutable version; never overwrites a prior one (Version requirement).</summary>
    public int AddVersion(
        string fileName,
        string storageReference,
        string contentType,
        long sizeBytes,
        string contentHash,
        Guid uploadedBy,
        DateTimeOffset uploadedAt)
    {
        if (IsDeleted)
        {
            throw new BusinessRuleViolationException("ATTACHMENT_DELETED", "Cannot add a version to a deleted attachment.");
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new DomainException("ATTACHMENT_FILE_NAME_REQUIRED", "An attachment version must have a file name.");
        }

        if (sizeBytes <= 0)
        {
            throw new DomainException("ATTACHMENT_CONTENT_REQUIRED", "An attachment version must have non-empty content.");
        }

        var nextVersionNumber = CurrentVersionNumber + 1;
        var version = new AttachmentVersion(Id, nextVersionNumber, storageReference, fileName, contentType, sizeBytes, contentHash, uploadedBy, uploadedAt);
        _versions.Add(version);
        CurrentVersionNumber = nextVersionNumber;
        FileName = fileName;
        MarkUpdated(uploadedBy, uploadedAt);

        RaiseDomainEvent(new AttachmentVersionAdded(Id, TenantId, CompanyId, nextVersionNumber, fileName));
        return nextVersionNumber;
    }

    public AttachmentVersion GetVersion(int? versionNumber) =>
        _versions.FirstOrDefault(v => v.VersionNumber == (versionNumber ?? CurrentVersionNumber))
            ?? throw new EntityNotFoundException("AttachmentVersion", versionNumber ?? CurrentVersionNumber);

    /// <summary>Soft delete only - never hard-deletes business data. Physical file purge, if any, is a separate retention process.</summary>
    public void Delete(Guid deletedBy, DateTimeOffset? deletedAt = null)
    {
        if (IsDeleted)
        {
            throw new BusinessRuleViolationException("ATTACHMENT_ALREADY_DELETED", "This attachment has already been deleted.");
        }

        MarkDeleted(deletedBy, deletedAt);
        RaiseDomainEvent(new AttachmentDeleted(Id, TenantId, CompanyId, EntityType, EntityId));
    }
}
