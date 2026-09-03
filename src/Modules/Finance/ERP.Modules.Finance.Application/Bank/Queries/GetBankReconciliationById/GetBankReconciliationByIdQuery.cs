using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Bank.Dtos;
using ERP.Modules.Finance.Application.Bank.Mapping;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IBankReconciliationRepository = global::ERP.Modules.Finance.Domain.Bank.IBankReconciliationRepository;

namespace ERP.Modules.Finance.Application.Bank.Queries.GetBankReconciliationById;

public sealed record GetBankReconciliationByIdQuery(Guid Id) : IQuery<BankReconciliationDto>;

public sealed class GetBankReconciliationByIdQueryHandler(IBankReconciliationRepository bankReconciliationRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetBankReconciliationByIdQuery, BankReconciliationDto>
{
    public async Task<BankReconciliationDto> Handle(GetBankReconciliationByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var reconciliation = await bankReconciliationRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("BankReconciliation", request.Id);

        reconciliation.EnsureBelongsToCompany(companyId);

        return reconciliation.ToDto();
    }
}
