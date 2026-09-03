using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Cash.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Cash.Queries.SearchCashTransactions;

public sealed record SearchCashTransactionsQuery(
    Guid CompanyId, PagedQueryParameters Parameters, Guid? CashAccountId, string? TransactionType, string? Status)
    : IQuery<PagedResult<CashTransactionDto>>;

public interface ICashTransactionSearchReadStore
{
    Task<PagedResult<CashTransactionDto>> SearchAsync(SearchCashTransactionsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchCashTransactionsQueryHandler(ICashTransactionSearchReadStore readStore)
    : IRequestHandler<SearchCashTransactionsQuery, PagedResult<CashTransactionDto>>
{
    public Task<PagedResult<CashTransactionDto>> Handle(SearchCashTransactionsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
