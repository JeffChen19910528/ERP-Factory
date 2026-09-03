using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Cash.Dtos;
using ERP.Modules.Finance.Application.Cash.Mapping;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using ICashReconciliationRepository = global::ERP.Modules.Finance.Domain.Cash.ICashReconciliationRepository;

namespace ERP.Modules.Finance.Application.Cash.Queries.GetCashReconciliationById;

public sealed record GetCashReconciliationByIdQuery(Guid Id) : IQuery<CashReconciliationDto>;

public sealed class GetCashReconciliationByIdQueryHandler(ICashReconciliationRepository cashReconciliationRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetCashReconciliationByIdQuery, CashReconciliationDto>
{
    public async Task<CashReconciliationDto> Handle(GetCashReconciliationByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var reconciliation = await cashReconciliationRepository.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new EntityNotFoundException("CashReconciliation", request.Id);

        reconciliation.EnsureBelongsToCompany(companyId);

        return reconciliation.ToDto();
    }
}
