using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Cash.Dtos;
using ERP.Modules.Finance.Application.Cash.Mapping;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;

namespace ERP.Modules.Finance.Application.Cash.Queries.GetCashAccountById;

public sealed record GetCashAccountByIdQuery(Guid Id) : IQuery<CashAccountDto>;

public sealed class GetCashAccountByIdQueryHandler(ICashAccountRepository cashAccountRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetCashAccountByIdQuery, CashAccountDto>
{
    public async Task<CashAccountDto> Handle(GetCashAccountByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var cashAccount = await cashAccountRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("CashAccount", request.Id);

        cashAccount.EnsureBelongsToCompany(companyId);

        return cashAccount.ToDto();
    }
}
