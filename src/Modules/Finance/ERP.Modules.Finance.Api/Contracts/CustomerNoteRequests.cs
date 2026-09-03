using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using CustomerNoteType = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerNoteType;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateCustomerNoteRequest(
    string NoteNumber, CustomerNoteType NoteType, Guid CustomerInvoiceId, Guid FiscalPeriodId, DateOnly PostingDate, string Description,
    IReadOnlyList<CustomerNoteLineRequest> Lines);
