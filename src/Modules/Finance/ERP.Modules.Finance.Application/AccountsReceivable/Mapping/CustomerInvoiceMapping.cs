using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using CustomerInvoiceAggregate = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoice;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Mapping;

public static class CustomerInvoiceMapping
{
    public static CustomerInvoiceDto ToDto(this CustomerInvoiceAggregate invoice) =>
        new(
            invoice.Id, invoice.InvoiceNumber, invoice.CustomerId, invoice.InvoiceRequestId, invoice.ReceivableAccountId,
            invoice.FiscalPeriodId, invoice.InvoiceDate, invoice.DueDate, invoice.Description, invoice.Status.ToString(),
            invoice.MatchStatus.ToString(), invoice.WorkflowInstanceId, invoice.VoucherId, invoice.ReceivedAmount, invoice.TotalAmount,
            invoice.OutstandingAmount, invoice.CollectionStatus.ToString(), invoice.RejectionReason,
            invoice.Lines.Select(l => new CustomerInvoiceLineDto(l.Id, l.AccountId, l.Amount, l.Description)).ToList());
}
