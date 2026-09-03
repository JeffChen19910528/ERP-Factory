using ERP.SharedKernel.Domain;

namespace ERP.Modules.Attachment.Domain.Attachments;

public interface IAttachmentRepository : IRepository<AttachmentFile, Guid>
{
    /// <summary>Excludes soft-deleted attachments. Paged, ordered by CreatedAt descending.</summary>
    Task<(IReadOnlyCollection<AttachmentFile> Items, int TotalCount)> GetByEntityAsync(
        Guid tenantId,
        Guid companyId,
        string entityType,
        Guid entityId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
}
