using System.Net.Http.Json;
using ERP.Modules.RfDevice.Application.Common.Ports;
using ERP.Modules.RfDevice.Domain.ScanCommands;

namespace ERP.Modules.RfDevice.Infrastructure.ExternalServices;

/// <summary>
/// The one, explicit cross-module dependency this entire module has - calls Barcode Foundation's own
/// public `POST /api/v1/barcode/parse` endpoint. See IBarcodeService for the rationale.
/// </summary>
public sealed class HttpBarcodeService(HttpClient httpClient) : IBarcodeService
{
    private sealed record ParseBarcodeRequest(string RawValue, string Symbology);

    private sealed record ParsedBarcodeEnvelope(bool Success, ParsedBarcodePayload? Data);

    private sealed record ParsedBarcodePayload(string Symbology, IReadOnlyDictionary<string, string> Fields, bool IsValid, IReadOnlyCollection<string> Errors);

    public async Task<BarcodeParseResult> ParseAsync(string rawValue, RfScanSymbology symbology, CancellationToken cancellationToken = default)
    {
        var response = await httpClient.PostAsJsonAsync(
            "/api/v1/barcode/parse", new ParseBarcodeRequest(rawValue, symbology.ToString()), cancellationToken);

        response.EnsureSuccessStatusCode();

        var envelope = await response.Content.ReadFromJsonAsync<ParsedBarcodeEnvelope>(cancellationToken);
        if (envelope?.Data is null)
        {
            return new BarcodeParseResult(false, new Dictionary<string, string>(), ["BARCODE_SERVICE_EMPTY_RESPONSE"]);
        }

        return new BarcodeParseResult(envelope.Data.IsValid, envelope.Data.Fields, envelope.Data.Errors);
    }
}
