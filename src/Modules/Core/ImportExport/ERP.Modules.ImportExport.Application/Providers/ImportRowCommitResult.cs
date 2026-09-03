using ERP.Modules.ImportExport.Domain.ImportBatches;

namespace ERP.Modules.ImportExport.Application.Providers;

/// <summary>Outcome of committing exactly one row. EntityId is an opaque provider-defined string (the only kind of identifier ImportExport itself can store, since it does not know any target module's real key shape) used later to reverse the row on rollback.</summary>
public sealed record ImportRowCommitResult(int RowNumber, ImportRowOperation Operation, string? EntityId, string? ErrorMessage);
