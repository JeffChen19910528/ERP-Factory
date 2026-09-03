namespace ERP.Modules.WarehouseManagement.Api.Authorization;

/// <summary>
/// Authorization policy codes used by WarehouseManagement Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class WarehouseManagementPermissions
{
    public const string WarehouseManagementBinChangeStatus = "WarehouseManagement.Bin.ChangeStatus";
    public const string WarehouseManagementBinCreate = "WarehouseManagement.Bin.Create";
    public const string WarehouseManagementBinDelete = "WarehouseManagement.Bin.Delete";
    public const string WarehouseManagementBinRead = "WarehouseManagement.Bin.Read";
    public const string WarehouseManagementBinUpdate = "WarehouseManagement.Bin.Update";
    public const string WarehouseManagementCrossDockCancel = "WarehouseManagement.CrossDock.Cancel";
    public const string WarehouseManagementCrossDockComplete = "WarehouseManagement.CrossDock.Complete";
    public const string WarehouseManagementCrossDockConfirmDestinationBin = "WarehouseManagement.CrossDock.ConfirmDestinationBin";
    public const string WarehouseManagementCrossDockConfirmItem = "WarehouseManagement.CrossDock.ConfirmItem";
    public const string WarehouseManagementCrossDockConfirmSourceBin = "WarehouseManagement.CrossDock.ConfirmSourceBin";
    public const string WarehouseManagementCrossDockCreate = "WarehouseManagement.CrossDock.Create";
    public const string WarehouseManagementCrossDockRead = "WarehouseManagement.CrossDock.Read";
    public const string WarehouseManagementCrossDockResolveException = "WarehouseManagement.CrossDock.ResolveException";
    public const string WarehouseManagementPickingCancel = "WarehouseManagement.Picking.Cancel";
    public const string WarehouseManagementPickingComplete = "WarehouseManagement.Picking.Complete";
    public const string WarehouseManagementPickingConfirm = "WarehouseManagement.Picking.Confirm";
    public const string WarehouseManagementPickingCreate = "WarehouseManagement.Picking.Create";
    public const string WarehouseManagementPickingRead = "WarehouseManagement.Picking.Read";
    public const string WarehouseManagementPickingReportException = "WarehouseManagement.Picking.ReportException";
    public const string WarehouseManagementPickingResolveException = "WarehouseManagement.Picking.ResolveException";
    public const string WarehouseManagementPickingShortPick = "WarehouseManagement.Picking.ShortPick";
    public const string WarehouseManagementPutAwayComplete = "WarehouseManagement.PutAway.Complete";
    public const string WarehouseManagementPutAwayConfirmBin = "WarehouseManagement.PutAway.ConfirmBin";
    public const string WarehouseManagementPutAwayConfirmItem = "WarehouseManagement.PutAway.ConfirmItem";
    public const string WarehouseManagementPutAwayCreate = "WarehouseManagement.PutAway.Create";
    public const string WarehouseManagementPutAwayRead = "WarehouseManagement.PutAway.Read";
    public const string WarehouseManagementPutAwayResolveException = "WarehouseManagement.PutAway.ResolveException";
    public const string WarehouseManagementWarehouseTaskAssign = "WarehouseManagement.WarehouseTask.Assign";
    public const string WarehouseManagementWarehouseTaskCancel = "WarehouseManagement.WarehouseTask.Cancel";
    public const string WarehouseManagementWarehouseTaskChangePriority = "WarehouseManagement.WarehouseTask.ChangePriority";
    public const string WarehouseManagementWarehouseTaskComplete = "WarehouseManagement.WarehouseTask.Complete";
    public const string WarehouseManagementWarehouseTaskCreate = "WarehouseManagement.WarehouseTask.Create";
    public const string WarehouseManagementWarehouseTaskRead = "WarehouseManagement.WarehouseTask.Read";
    public const string WarehouseManagementWarehouseTaskStart = "WarehouseManagement.WarehouseTask.Start";
    public const string WarehouseManagementWaveCancel = "WarehouseManagement.Wave.Cancel";
    public const string WarehouseManagementWaveChangePriority = "WarehouseManagement.Wave.ChangePriority";
    public const string WarehouseManagementWaveCreate = "WarehouseManagement.Wave.Create";
    public const string WarehouseManagementWaveGenerate = "WarehouseManagement.Wave.Generate";
    public const string WarehouseManagementWaveRead = "WarehouseManagement.Wave.Read";
    public const string WarehouseManagementWaveRelease = "WarehouseManagement.Wave.Release";
}
