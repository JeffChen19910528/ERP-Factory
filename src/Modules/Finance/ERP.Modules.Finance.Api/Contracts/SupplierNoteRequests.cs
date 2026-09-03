using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using SupplierNoteType = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierNoteType;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateSupplierNoteRequest(
    string NoteNumber, SupplierNoteType NoteType, Guid SupplierInvoiceId, Guid FiscalPeriodId, DateOnly PostingDate, string Description,
    IReadOnlyList<SupplierNoteLineRequest> Lines);
