using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Mapping;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;

namespace ERP.Modules.Finance.Application.Bank.Queries.GetBankAccountById;

public sealed record GetBankAccountByIdQuery(Guid Id) : IQuery<BankAccountDto>;

public sealed class GetBankAccountByIdQueryHandler(IBankAccountRepository bankAccountRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetBankAccountByIdQuery, BankAccountDto>
{
    public async Task<BankAccountDto> Handle(GetBankAccountByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var bankAccount = await bankAccountRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("BankAccount", request.Id);

        bankAccount.EnsureBelongsToCompany(companyId);

        return bankAccount.ToDto();
    }
}
