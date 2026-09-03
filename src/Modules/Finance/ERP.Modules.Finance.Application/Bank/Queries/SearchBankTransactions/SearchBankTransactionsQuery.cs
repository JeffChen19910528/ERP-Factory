using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Bank.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Bank.Queries.SearchBankTransactions;

public sealed record SearchBankTransactionsQuery(
    Guid CompanyId, PagedQueryParameters Parameters, Guid? BankAccountId, string? TransactionType, string? Status)
    : IQuery<PagedResult<BankTransactionDto>>;

public interface IBankTransactionSearchReadStore
{
    Task<PagedResult<BankTransactionDto>> SearchAsync(SearchBankTransactionsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchBankTransactionsQueryHandler(IBankTransactionSearchReadStore readStore)
    : IRequestHandler<SearchBankTransactionsQuery, PagedResult<BankTransactionDto>>
{
    public Task<PagedResult<BankTransactionDto>> Handle(SearchBankTransactionsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
