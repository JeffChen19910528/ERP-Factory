using ERP.Modules.RfDevice.Application.Common.Ports;
using ERP.Modules.RfDevice.Domain.ScanCommands;

namespace ERP.Modules.RfDevice.Application.ScanCommands.Services;

/// <summary>Shared by SubmitScanCommand and SyncScanCommands - calls Barcode Foundation's Parse exactly
/// once per new scan and transitions the RfScanCommand accordingly (Business Rules 6-7,
/// docs/specifications/usecases/core/RfDeviceFoundation.md). A parse failure (network error or
/// IsValid == false) never throws past this point - it is a normal, expected outcome for a mis-scan.</summary>
public static class ScanCommandParser
{
    public static async Task ParseAndTransitionAsync(
        RfScanCommand scanCommand, RfScanSymbology symbology, IBarcodeService barcodeService, Guid actorId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await barcodeService.ParseAsync(scanCommand.RawValue, symbology, cancellationToken);
            if (result.IsValid)
            {
                scanCommand.MarkParsedAndDispatched(result.Fields, actorId);
            }
            else
            {
                scanCommand.MarkFailed(string.Join(", ", result.Errors), actorId);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            scanCommand.MarkFailed("Barcode Foundation was unreachable while parsing this scan.", actorId);
        }
    }
}
