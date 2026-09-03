using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Cash.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Cash.Queries.GetCashRegister;

/// <summary>The "cash book" view (docs/specifications/usecases/finance/CashManagement.md, "Cash
/// Transaction") - every Posted Cash Transaction matching the filter plus Receipts/Payments/Count totals
/// across the full filtered set, not one page, mirrors GetJournalRegisterQuery's own shape exactly.</summary>
public sealed record GetCashRegisterQuery(Guid CompanyId, Guid? CashAccountId, DateOnly? DateFrom, DateOnly? DateTo, string? TransactionType)
    : IQuery<CashRegisterDto>;

public interface ICashRegisterReadStore
{
    Task<CashRegisterDto> GetAsync(GetCashRegisterQuery query, CancellationToken cancellationToken = default);
}

public sealed class GetCashRegisterQueryHandler(ICashRegisterReadStore readStore) : IRequestHandler<GetCashRegisterQuery, CashRegisterDto>
{
    public Task<CashRegisterDto> Handle(GetCashRegisterQuery request, CancellationToken cancellationToken) =>
        readStore.GetAsync(request, cancellationToken);
}
