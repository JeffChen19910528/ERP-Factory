namespace ERP.Modules.RfDevice.Domain.ScanCommands;

public enum RfScanCommandStatus
{
    Received = 0,
    Parsed = 1,
    Dispatched = 2,
    Failed = 3
}
