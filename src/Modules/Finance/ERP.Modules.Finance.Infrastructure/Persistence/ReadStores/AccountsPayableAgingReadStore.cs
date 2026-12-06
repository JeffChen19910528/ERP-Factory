using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using ERP.Modules.Finance.Application.AccountsPayable.Queries.GetAccountsPayableAging;
using Microsoft.EntityFrameworkCore;
using SupplierInvoiceStatus = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoiceStatus;
using SupplierNoteStatus = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNoteStatus;
using SupplierNoteType = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNoteType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

/// <summary>The Aging report (docs/specifications/usecases/finance/AccountsPayable.md, Business Rule 9) - a
/// computed read, never stored state. Net outstanding per Invoice nets in every Approved Credit/Debit Note
/// referencing it; fully paid/adjusted Invoices are excluded.</summary>
public sealed class AccountsPayableAgingReadStore(FinanceDbContext dbContext) : IAccountsPayableAgingReadStore
{
    public async Task<AccountsPayableAgingDto> GetAsync(GetAccountsPayableAgingQuery query, CancellationToken cancellationToken = default)
    {
        var invoices = await dbContext.SupplierInvoices.AsNoTracking()
            .Where(i => i.CompanyId == query.CompanyId && i.Status == SupplierInvoiceStatus.Approved)
            .ToListAsync(cancellationToken);

        var notes = await dbContext.SupplierNotes.AsNoTracking()
            .Where(n => n.CompanyId == query.CompanyId && n.Status == SupplierNoteStatus.Approved)
            .ToListAsync(cancellationToken);

        var notesByInvoice = notes.GroupBy(n => n.SupplierInvoiceId).ToDictionary(g => g.Key, g => g.ToList());

        var rows = new List<AccountsPayableAgingRowDto>();

        foreach (var supplierGroup in invoices.GroupBy(i => i.SupplierId))
        {
            decimal current = 0, days1To30 = 0, days31To60 = 0, days61To90 = 0, days90Plus = 0;

            foreach (var invoice in supplierGroup)
            {
                var noteNetAdjustment = notesByInvoice.TryGetValue(invoice.Id, out var invoiceNotes)
                    ? invoiceNotes.Sum(n => n.NoteType == SupplierNoteType.Credit ? -n.TotalAmount : n.TotalAmount)
                    : 0m;

                var netOutstanding = invoice.OutstandingAmount + noteNetAdjustment;
                if (netOutstanding <= 0)
                {
                    continue;
                }

                var daysOverdue = query.AsOfDate.DayNumber - invoice.DueDate.DayNumber;

                if (daysOverdue <= 0)
                {
                    current += netOutstanding;
                }
                else if (daysOverdue <= 30)
                {
                    days1To30 += netOutstanding;
                }
                else if (daysOverdue <= 60)
                {
                    days31To60 += netOutstanding;
                }
                else if (daysOverdue <= 90)
                {
                    days61To90 += netOutstanding;
                }
                else
                {
                    days90Plus += netOutstanding;
                }
            }

            var supplierTotal = current + days1To30 + days31To60 + days61To90 + days90Plus;
            if (supplierTotal <= 0)
            {
                continue;
            }

            rows.Add(new AccountsPayableAgingRowDto(supplierGroup.Key, current, days1To30, days31To60, days61To90, days90Plus, supplierTotal));
        }

        return new AccountsPayableAgingDto(rows, rows.Sum(r => r.Total));
    }
}
