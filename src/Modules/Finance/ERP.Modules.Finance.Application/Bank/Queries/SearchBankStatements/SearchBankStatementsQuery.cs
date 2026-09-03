using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Bank.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Bank.Queries.SearchBankStatements;

public sealed record SearchBankStatementsQuery(Guid CompanyId, PagedQueryParameters Parameters, Guid? BankAccountId)
    : IQuery<PagedResult<BankStatementDto>>;

public interface IBankStatementSearchReadStore
{
    Task<PagedResult<BankStatementDto>> SearchAsync(SearchBankStatementsQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchBankStatementsQueryHandler(IBankStatementSearchReadStore readStore)
    : IRequestHandler<SearchBankStatementsQuery, PagedResult<BankStatementDto>>
{
    public Task<PagedResult<BankStatementDto>> Handle(SearchBankStatementsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
