namespace ERP.Modules.Reporting.Application.Export;

/// <summary>
/// Persists an executed report's exported bytes and returns an opaque reference the same execution's
/// download endpoint later resolves back to (Content, ContentType, FileName). Infrastructure provides the
/// concrete implementation (local/shared filesystem for this pass - see README's "known gaps" for the
/// cloud-storage follow-up).
/// </summary>
public interface IReportResultStorage
{
    Task<string> SaveAsync(Guid tenantId, Guid executionId, string fileName, byte[] content, string contentType, CancellationToken cancellationToken = default);

    Task<ReportResultFile> ReadAsync(string reference, CancellationToken cancellationToken = default);
}

public sealed record ReportResultFile(byte[] Content, string ContentType, string FileName);
