using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Bank.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Bank.Queries.GetBankRegister;

/// <summary>The "bank book" view (docs/specifications/usecases/finance/BankManagement.md, "Bank
/// Transaction") - every Posted Bank Transaction matching the filter plus Deposits/Withdrawals/Count totals
/// across the full filtered set, not one page, mirrors GetCashRegisterQuery's own shape exactly.</summary>
public sealed record GetBankRegisterQuery(Guid CompanyId, Guid? BankAccountId, DateOnly? DateFrom, DateOnly? DateTo, string? TransactionType)
    : IQuery<BankRegisterDto>;

public interface IBankRegisterReadStore
{
    Task<BankRegisterDto> GetAsync(GetBankRegisterQuery query, CancellationToken cancellationToken = default);
}

public sealed class GetBankRegisterQueryHandler(IBankRegisterReadStore readStore) : IRequestHandler<GetBankRegisterQuery, BankRegisterDto>
{
    public Task<BankRegisterDto> Handle(GetBankRegisterQuery request, CancellationToken cancellationToken) =>
        readStore.GetAsync(request, cancellationToken);
}
