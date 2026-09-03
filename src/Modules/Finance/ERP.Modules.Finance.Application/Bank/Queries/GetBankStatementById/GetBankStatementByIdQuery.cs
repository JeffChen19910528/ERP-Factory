using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Mapping;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IBankStatementRepository = global::ERP.Modules.Finance.Domain.Bank.IBankStatementRepository;

namespace ERP.Modules.Finance.Application.Bank.Queries.GetBankStatementById;

public sealed record GetBankStatementByIdQuery(Guid Id) : IQuery<BankStatementDto>;

public sealed class GetBankStatementByIdQueryHandler(IBankStatementRepository bankStatementRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetBankStatementByIdQuery, BankStatementDto>
{
    public async Task<BankStatementDto> Handle(GetBankStatementByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var statement = await bankStatementRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("BankStatement", request.Id);

        statement.EnsureBelongsToCompany(companyId);

        return statement.ToDto();
    }
}
