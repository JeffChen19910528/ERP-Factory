using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.GetCustomerStatement;
using Microsoft.EntityFrameworkCore;
using CustomerInvoiceStatus = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoiceStatus;
using CustomerNoteStatus = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNoteStatus;
using CustomerNoteType = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNoteType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

/// <summary>The Customer Statement (docs/specifications/usecases/finance/AccountsReceivable.md, Business
/// Rule 10) - every Approved Invoice/Note for one Customer in chronological order plus a running balance,
/// mirrors VendorStatementReadStore exactly.</summary>
public sealed class CustomerStatementReadStore(FinanceDbContext dbContext) : ICustomerStatementReadStore
{
    public async Task<CustomerStatementDto> GetAsync(GetCustomerStatementQuery query, CancellationToken cancellationToken = default)
    {
        var invoices = await dbContext.CustomerInvoices.AsNoTracking()
            .Where(i => i.CompanyId == query.CompanyId && i.CustomerId == query.CustomerId && i.Status == CustomerInvoiceStatus.Approved
                && i.InvoiceDate >= query.DateFrom && i.InvoiceDate <= query.DateTo)
            .ToListAsync(cancellationToken);

        var invoiceIds = invoices.Select(i => i.Id).ToList();

        var notes = await dbContext.CustomerNotes.AsNoTracking()
            .Where(n => n.CompanyId == query.CompanyId && n.Status == CustomerNoteStatus.Approved && invoiceIds.Contains(n.CustomerInvoiceId)
                && n.PostingDate >= query.DateFrom && n.PostingDate <= query.DateTo)
            .ToListAsync(cancellationToken);

        var entries = invoices
            .Select(i => (Id: i.Id, DocumentType: "CustomerInvoice", DocumentNumber: i.InvoiceNumber, Date: i.InvoiceDate,
                Description: i.Description, Amount: i.TotalAmount))
            .Concat(notes.Select(n => (Id: n.Id, DocumentType: n.NoteType == CustomerNoteType.Credit ? "CreditNote" : "DebitNote",
                DocumentNumber: n.NoteNumber, Date: n.PostingDate, Description: n.Description,
                Amount: n.NoteType == CustomerNoteType.Credit ? -n.TotalAmount : n.TotalAmount)))
            .OrderBy(e => e.Date)
            .ToList();

        var rows = new List<CustomerStatementRowDto>(entries.Count);
        var runningBalance = 0m;

        foreach (var entry in entries)
        {
            runningBalance += entry.Amount;
            rows.Add(new CustomerStatementRowDto(entry.Id, entry.DocumentType, entry.DocumentNumber, entry.Date, entry.Description, entry.Amount, runningBalance));
        }

        return new CustomerStatementDto(query.CustomerId, rows, runningBalance);
    }
}
