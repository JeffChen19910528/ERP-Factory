namespace ERP.BuildingBlocks.Application.Auditing;

/// <summary>
/// Implemented by Commands whose execution must produce an immutable Audit record.
/// Audit module subscribes to <see cref="AuditEntryRequested"/> - no module writes to the Audit tables directly
/// (module-boundary-standard.md: cross-module communication only through Events).
/// </summary>
public interface IAuditableCommand
{
    string ModuleName { get; }

    string EntityName { get; }

    string Action { get; }

    string? EntityId { get; }
}
