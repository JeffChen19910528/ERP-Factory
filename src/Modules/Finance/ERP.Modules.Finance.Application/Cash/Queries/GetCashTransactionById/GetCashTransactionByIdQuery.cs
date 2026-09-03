using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Cash.Dtos;
using ERP.Modules.Finance.Application.Cash.Mapping;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ICashTransactionRepository = global::ERP.Modules.Finance.Domain.Cash.ICashTransactionRepository;

namespace ERP.Modules.Finance.Application.Cash.Queries.GetCashTransactionById;

public sealed record GetCashTransactionByIdQuery(Guid Id) : IQuery<CashTransactionDto>;

public sealed class GetCashTransactionByIdQueryHandler(ICashTransactionRepository cashTransactionRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetCashTransactionByIdQuery, CashTransactionDto>
{
    public async Task<CashTransactionDto> Handle(GetCashTransactionByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var transaction = await cashTransactionRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("CashTransaction", request.Id);

        transaction.EnsureBelongsToCompany(companyId);

        return transaction.ToDto();
    }
}
