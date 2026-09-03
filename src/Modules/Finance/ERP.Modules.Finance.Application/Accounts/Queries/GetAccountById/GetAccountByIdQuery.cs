using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Accounts.Dtos;
using ERP.Modules.Finance.Application.Accounts.Mapping;
using ERP.Modules.Finance.Application.Accounts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.Accounts.Queries.GetAccountById;

public sealed record GetAccountByIdQuery(Guid AccountId) : IQuery<AccountDto>;

public sealed class GetAccountByIdQueryHandler(IAccountRepository accountRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetAccountByIdQuery, AccountDto>
{
    public async Task<AccountDto> Handle(GetAccountByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException("Account", request.AccountId);

        account.EnsureBelongsToCompany(companyId);

        return account.ToDto();
    }
}
