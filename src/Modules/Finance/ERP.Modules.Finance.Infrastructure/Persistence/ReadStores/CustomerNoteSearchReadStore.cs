using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using ERP.Modules.Finance.Application.AccountsReceivable.Mapping;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.SearchCustomerNotes;
using Microsoft.EntityFrameworkCore;
using CustomerNoteStatus = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNoteStatus;
using CustomerNoteType = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNoteType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class CustomerNoteSearchReadStore(FinanceDbContext dbContext) : ICustomerNoteSearchReadStore
{
    public async Task<PagedResult<CustomerNoteDto>> SearchAsync(SearchCustomerNotesQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var notes = dbContext.CustomerNotes.AsNoTracking().Include(n => n.Lines).Where(n => n.CompanyId == query.CompanyId).AsQueryable();

        if (query.CustomerInvoiceId.HasValue)
        {
            notes = notes.Where(n => n.CustomerInvoiceId == query.CustomerInvoiceId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.NoteType) && Enum.TryParse<CustomerNoteType>(query.NoteType, true, out var noteType))
        {
            notes = notes.Where(n => n.NoteType == noteType);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<CustomerNoteStatus>(query.Status, true, out var status))
        {
            notes = notes.Where(n => n.Status == status);
        }

        var totalCount = await notes.LongCountAsync(cancellationToken);

        var materialized = await notes.ToListAsync(cancellationToken);
        var ordered = materialized.OrderByDescending(n => n.CreatedAt);
        var page = ordered.Skip((parameters.Page - 1) * parameters.PageSize).Take(parameters.PageSize).ToList();
        var items = page.Select(n => n.ToDto()).ToList();

        return new PagedResult<CustomerNoteDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
