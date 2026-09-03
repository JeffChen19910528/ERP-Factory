namespace ERP.Modules.Purchase.Api.Contracts;

public sealed record CreateRfqRequest(
    IReadOnlyCollection<Guid> PurchaseRequestIds,
    DateOnly ExpirationDate,
    string? Remark);

public sealed record InviteRfqSupplierRequest(Guid SupplierId);

public sealed record ReviseRfqRequest(DateOnly NewExpirationDate);
