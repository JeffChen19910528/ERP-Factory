using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Mapping;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IBankTransactionRepository = global::ERP.Modules.Finance.Domain.Bank.IBankTransactionRepository;

namespace ERP.Modules.Finance.Application.Bank.Queries.GetBankTransactionById;

public sealed record GetBankTransactionByIdQuery(Guid Id) : IQuery<BankTransactionDto>;

public sealed class GetBankTransactionByIdQueryHandler(IBankTransactionRepository bankTransactionRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetBankTransactionByIdQuery, BankTransactionDto>
{
    public async Task<BankTransactionDto> Handle(GetBankTransactionByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var transaction = await bankTransactionRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("BankTransaction", request.Id);

        transaction.EnsureBelongsToCompany(companyId);

        return transaction.ToDto();
    }
}
