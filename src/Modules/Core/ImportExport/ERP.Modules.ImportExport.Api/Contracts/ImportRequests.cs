using ERP.Modules.ImportExport.Domain.ImportBatches;
using Microsoft.AspNetCore.Http;

namespace ERP.Modules.ImportExport.Api.Contracts;

/// <summary>Bound from multipart/form-data - the uploaded file is never trusted (security-standard.md); UploadImportFileCommand re-validates extension/size regardless of what the client claims.</summary>
public sealed class UploadImportFileRequest
{
    public string EntityKey { get; set; } = null!;

    public ImportFileFormat Format { get; set; }

    public IFormFile File { get; set; } = null!;
}
