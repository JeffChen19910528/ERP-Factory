namespace ERP.Modules.Finance.Application.AccountsReceivable.Dtos;

public sealed record CustomerInvoiceLineDto(Guid Id, Guid AccountId, decimal Amount, string? Description);

public sealed record CustomerInvoiceDto(
    Guid Id, string InvoiceNumber, Guid CustomerId, Guid? InvoiceRequestId, Guid ReceivableAccountId, Guid FiscalPeriodId,
    DateOnly InvoiceDate, DateOnly DueDate, string Description, string Status, string MatchStatus, Guid? WorkflowInstanceId, Guid? VoucherId,
    decimal ReceivedAmount, decimal TotalAmount, decimal OutstandingAmount, string CollectionStatus, string? RejectionReason,
    IReadOnlyList<CustomerInvoiceLineDto> Lines);

public sealed record CustomerInvoiceLineRequest(Guid AccountId, decimal Amount, string? Description);
