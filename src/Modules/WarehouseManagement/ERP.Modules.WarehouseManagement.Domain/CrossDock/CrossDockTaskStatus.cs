namespace ERP.Modules.WarehouseManagement.Domain.CrossDock;

/// <summary>Workflow, docs/specifications/usecases/warehouse/CrossDock.md.</summary>
public enum CrossDockTaskStatus
{
    Identified = 0,
    Confirmed = 1,
    Exception = 2,
    Completed = 3,
    Cancelled = 4
}
