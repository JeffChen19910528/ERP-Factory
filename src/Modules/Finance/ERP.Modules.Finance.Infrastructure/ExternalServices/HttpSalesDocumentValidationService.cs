using System.Net;
using System.Net.Http.Json;
using ERP.Modules.Finance.Application.Common.Ports;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Finance.Infrastructure.ExternalServices;

/// <summary>Validates an Invoice Request reference against Sales' own public REST API for Invoice Request
/// Matching - mirrors HttpPurchaseDocumentValidationService's own try/catch/404 pattern exactly. Finance
/// never references ERP.Modules.Sales.* anywhere (docs/specifications/usecases/finance/
/// AccountsReceivable.md, Business Rule 3).</summary>
public sealed class HttpSalesDocumentValidationService(HttpClient httpClient, ILogger<HttpSalesDocumentValidationService> logger)
    : ISalesDocumentValidationService
{
    private sealed record InvoiceRequestEnvelope(bool Success, InvoiceRequestPayload? Data);

    private sealed record InvoiceRequestPayload(Guid Id, Guid CustomerId, string Status, decimal RequestedAmount);

    public async Task<InvoiceRequestValidationResult> GetInvoiceRequestAsync(Guid invoiceRequestId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await httpClient.GetAsync($"/api/v1/sales/invoice-requests/{invoiceRequestId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new InvoiceRequestValidationResult(Exists: false, CustomerId: null, Status: null, RequestedAmount: 0m);
            }

            response.EnsureSuccessStatusCode();

            var envelope = await response.Content.ReadFromJsonAsync<InvoiceRequestEnvelope>(cancellationToken);
            return envelope?.Data is null
                ? new InvoiceRequestValidationResult(Exists: false, CustomerId: null, Status: null, RequestedAmount: 0m)
                : new InvoiceRequestValidationResult(Exists: true, CustomerId: envelope.Data.CustomerId, Status: envelope.Data.Status, RequestedAmount: envelope.Data.RequestedAmount);
        }
        catch (Exception ex) when (ex is HttpRequestException or NotSupportedException)
        {
            logger.LogError(ex, "Failed to validate Invoice Request {InvoiceRequestId} against the Sales module", invoiceRequestId);
            return new InvoiceRequestValidationResult(Exists: false, CustomerId: null, Status: null, RequestedAmount: 0m);
        }
    }
}
