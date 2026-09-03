namespace ERP.Modules.Sales.Domain.InvoiceRequests;

/// <summary>
/// Sales' request for Finance to invoice a Shipped/Delivered Sales Order. Finance (Phase 7, does not
/// exist yet) will consume an Approved InvoiceRequest as the source document for Accounts Receivable -
/// this aggregate's own lifecycle deliberately stops here; no GL posting, invoice numbering-that-
/// implies-real-invoicing, or payment step exists anywhere in this platform yet.
/// </summary>
public enum InvoiceRequestStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Rejected = 3,
    Cancelled = 4
}
