using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using ERP.Modules.Finance.Application.AccountsPayable.Mapping;
using ERP.Modules.Finance.Application.AccountsPayable.Queries.SearchSupplierNotes;
using Microsoft.EntityFrameworkCore;
using SupplierNoteStatus = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNoteStatus;
using SupplierNoteType = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNoteType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class SupplierNoteSearchReadStore(FinanceDbContext dbContext) : ISupplierNoteSearchReadStore
{
    public async Task<PagedResult<SupplierNoteDto>> SearchAsync(SearchSupplierNotesQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var notes = dbContext.SupplierNotes.AsNoTracking().Include(n => n.Lines).Where(n => n.CompanyId == query.CompanyId).AsQueryable();

        if (query.SupplierInvoiceId.HasValue)
        {
            notes = notes.Where(n => n.SupplierInvoiceId == query.SupplierInvoiceId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.NoteType) && Enum.TryParse<SupplierNoteType>(query.NoteType, true, out var noteType))
        {
            notes = notes.Where(n => n.NoteType == noteType);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<SupplierNoteStatus>(query.Status, true, out var status))
        {
            notes = notes.Where(n => n.Status == status);
        }

        var totalCount = await notes.LongCountAsync(cancellationToken);

        var materialized = await notes.ToListAsync(cancellationToken);
        var ordered = materialized.OrderByDescending(n => n.CreatedAt);
        var page = ordered.Skip((parameters.Page - 1) * parameters.PageSize).Take(parameters.PageSize).ToList();
        var items = page.Select(n => n.ToDto()).ToList();

        return new PagedResult<SupplierNoteDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
