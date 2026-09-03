namespace ERP.Modules.Purchase.Application.Rfqs.Dtos;

public sealed record RfqLineDto(Guid Id, Guid ProductId, string? Description, decimal Quantity, Guid WarehouseId);

public sealed record RfqSupplierDto(Guid Id, Guid SupplierId, DateTimeOffset InvitedAt);

public sealed record RfqDto(
    Guid Id,
    string Code,
    Guid? PreviousRfqId,
    DateOnly ExpirationDate,
    string? Remark,
    string Status,
    IReadOnlyCollection<Guid> SourcePurchaseRequestIds,
    IReadOnlyCollection<RfqLineDto> Lines,
    IReadOnlyCollection<RfqSupplierDto> Suppliers);
