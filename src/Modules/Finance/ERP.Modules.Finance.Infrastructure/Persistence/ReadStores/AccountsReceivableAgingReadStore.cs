using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.GetAccountsReceivableAging;
using Microsoft.EntityFrameworkCore;
using CustomerInvoiceStatus = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoiceStatus;
using CustomerNoteStatus = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNoteStatus;
using CustomerNoteType = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNoteType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

/// <summary>The Aging report (docs/specifications/usecases/finance/AccountsReceivable.md, Business Rule 9)
/// - a computed read, never stored state. Net outstanding per Invoice nets in every Approved Credit/Debit
/// Note referencing it; fully collected Invoices are excluded. Mirrors AccountsPayableAgingReadStore
/// exactly, on the receivable side.</summary>
public sealed class AccountsReceivableAgingReadStore(FinanceDbContext dbContext) : IAccountsReceivableAgingReadStore
{
    public async Task<AccountsReceivableAgingDto> GetAsync(GetAccountsReceivableAgingQuery query, CancellationToken cancellationToken = default)
    {
        var invoices = await dbContext.CustomerInvoices.AsNoTracking()
            .Where(i => i.CompanyId == query.CompanyId && i.Status == CustomerInvoiceStatus.Approved)
            .ToListAsync(cancellationToken);

        var notes = await dbContext.CustomerNotes.AsNoTracking()
            .Where(n => n.CompanyId == query.CompanyId && n.Status == CustomerNoteStatus.Approved)
            .ToListAsync(cancellationToken);

        var notesByInvoice = notes.GroupBy(n => n.CustomerInvoiceId).ToDictionary(g => g.Key, g => g.ToList());

        var rows = new List<AccountsReceivableAgingRowDto>();

        foreach (var customerGroup in invoices.GroupBy(i => i.CustomerId))
        {
            decimal current = 0, days1To30 = 0, days31To60 = 0, days61To90 = 0, days90Plus = 0;

            foreach (var invoice in customerGroup)
            {
                var noteNetAdjustment = notesByInvoice.TryGetValue(invoice.Id, out var invoiceNotes)
                    ? invoiceNotes.Sum(n => n.NoteType == CustomerNoteType.Credit ? -n.TotalAmount : n.TotalAmount)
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

            var customerTotal = current + days1To30 + days31To60 + days61To90 + days90Plus;
            if (customerTotal <= 0)
            {
                continue;
            }

            rows.Add(new AccountsReceivableAgingRowDto(customerGroup.Key, current, days1To30, days31To60, days61To90, days90Plus, customerTotal));
        }

        return new AccountsReceivableAgingDto(rows, rows.Sum(r => r.Total));
    }
}
