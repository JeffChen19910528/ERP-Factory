using ERP.Modules.ImportExport.Domain.ExportBatches;

namespace ERP.Modules.ImportExport.Api.Contracts;

public sealed record RunExportRequest(string EntityKey, IReadOnlyDictionary<string, string> Parameters, ExportFileFormat Format);
