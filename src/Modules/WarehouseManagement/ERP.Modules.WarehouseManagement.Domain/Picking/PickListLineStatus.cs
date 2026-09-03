namespace ERP.Modules.WarehouseManagement.Domain.Picking;

public enum PickListLineStatus
{
    Pending = 0,
    InProgress = 1,
    Picked = 2,
    ShortPicked = 3,
    Exception = 4
}
