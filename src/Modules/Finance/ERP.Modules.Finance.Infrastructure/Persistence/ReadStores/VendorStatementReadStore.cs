using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using ERP.Modules.Finance.Application.AccountsPayable.Queries.GetVendorStatement;
using Microsoft.EntityFrameworkCore;
using SupplierInvoiceStatus = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoiceStatus;
using SupplierNoteStatus = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNoteStatus;
using SupplierNoteType = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNoteType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

/// <summary>The Vendor Statement (docs/specifications/usecases/finance/AccountsPayable.md, Business Rule
/// 10) - every Approved Invoice/Note for one Supplier in chronological order plus a running balance, mirrors
/// Journal Register's own rows-plus-totals shape.</summary>
public sealed class VendorStatementReadStore(FinanceDbContext dbContext) : IVendorStatementReadStore
{
    public async Task<VendorStatementDto> GetAsync(GetVendorStatementQuery query, CancellationToken cancellationToken = default)
    {
        var invoices = await dbContext.SupplierInvoices.AsNoTracking()
            .Where(i => i.CompanyId == query.CompanyId && i.SupplierId == query.SupplierId && i.Status == SupplierInvoiceStatus.Approved
                && i.InvoiceDate >= query.DateFrom && i.InvoiceDate <= query.DateTo)
            .ToListAsync(cancellationToken);

        var invoiceIds = invoices.Select(i => i.Id).ToList();

        var notes = await dbContext.SupplierNotes.AsNoTracking()
            .Where(n => n.CompanyId == query.CompanyId && n.Status == SupplierNoteStatus.Approved && invoiceIds.Contains(n.SupplierInvoiceId)
                && n.PostingDate >= query.DateFrom && n.PostingDate <= query.DateTo)
            .ToListAsync(cancellationToken);

        var entries = invoices
            .Select(i => (Id: i.Id, DocumentType: "SupplierInvoice", DocumentNumber: i.InvoiceNumber, Date: i.InvoiceDate,
                Description: i.Description, Amount: i.TotalAmount))
            .Concat(notes.Select(n => (Id: n.Id, DocumentType: n.NoteType == SupplierNoteType.Credit ? "CreditNote" : "DebitNote",
                DocumentNumber: n.NoteNumber, Date: n.PostingDate, Description: n.Description,
                Amount: n.NoteType == SupplierNoteType.Credit ? -n.TotalAmount : n.TotalAmount)))
            .OrderBy(e => e.Date)
            .ToList();

        var rows = new List<VendorStatementRowDto>(entries.Count);
        var runningBalance = 0m;

        foreach (var entry in entries)
        {
            runningBalance += entry.Amount;
            rows.Add(new VendorStatementRowDto(entry.Id, entry.DocumentType, entry.DocumentNumber, entry.Date, entry.Description, entry.Amount, runningBalance));
        }

        return new VendorStatementDto(query.SupplierId, rows, runningBalance);
    }
}
