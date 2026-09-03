using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Accounts.Dtos;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using AccountAggregate = global::ERP.Modules.Finance.Domain.Accounts.Account;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.Accounts.Queries.GetAccountTree;

/// <summary>Computed read (Business Rule 11, docs/specifications/usecases/finance/ChartOfAccounts.md) -
/// loads every Account for the caller's Company (flat), then assembles the parent/child tree in memory.
/// Rooted at every Account with no parent, or, if <see cref="RootAccountId"/> is supplied, rooted there
/// instead. No materialized/cached tree state is persisted.</summary>
public sealed record GetAccountTreeQuery(Guid? RootAccountId) : IQuery<IReadOnlyList<AccountTreeNodeDto>>;

public sealed class GetAccountTreeQueryHandler(IAccountRepository accountRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetAccountTreeQuery, IReadOnlyList<AccountTreeNodeDto>>
{
    public async Task<IReadOnlyList<AccountTreeNodeDto>> Handle(GetAccountTreeQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var accounts = await accountRepository.GetAllByCompanyAsync(companyId, cancellationToken);

        if (request.RootAccountId.HasValue && accounts.All(a => a.Id != request.RootAccountId.Value))
        {
            throw new EntityNotFoundException("Account", request.RootAccountId.Value);
        }

        var childrenByParent = accounts
            .Where(a => a.ParentAccountId.HasValue)
            .GroupBy(a => a.ParentAccountId!.Value)
            .ToDictionary(g => g.Key, g => g.ToList());

        AccountTreeNodeDto BuildNode(AccountAggregate account) => new(
            account.Id,
            account.AccountCode,
            account.AccountName,
            account.AccountGroup.ToString(),
            account.AccountCategory.ToString(),
            account.AccountType.ToString(),
            account.Status.ToString(),
            childrenByParent.TryGetValue(account.Id, out var children)
                ? children.Select(BuildNode).ToList()
                : []);

        var roots = request.RootAccountId.HasValue
            ? accounts.Where(a => a.Id == request.RootAccountId.Value)
            : accounts.Where(a => !a.ParentAccountId.HasValue);

        return roots.Select(BuildNode).ToList();
    }
}
