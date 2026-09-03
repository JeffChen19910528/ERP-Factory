using ERP.Modules.Finance.Application.Vouchers.Dtos;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateVoucherRequest(
    string VoucherNumber, VoucherType VoucherType, Guid FiscalPeriodId, DateOnly PostingDate, string Description,
    IReadOnlyList<VoucherLineRequest> Lines);

public sealed record ReverseVoucherRequest(DateOnly ReversalPostingDate);
