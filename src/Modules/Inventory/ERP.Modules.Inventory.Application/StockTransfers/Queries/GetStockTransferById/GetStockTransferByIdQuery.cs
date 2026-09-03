using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.StockTransfers.Dtos;
using ERP.Modules.Inventory.Application.StockTransfers.Mapping;
using ERP.Modules.Inventory.Application.StockTransfers.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IStockTransferRepository = global::ERP.Modules.Inventory.Domain.StockTransfers.IStockTransferRepository;

namespace ERP.Modules.Inventory.Application.StockTransfers.Queries.GetStockTransferById;

public sealed record GetStockTransferByIdQuery(Guid StockTransferId) : IQuery<StockTransferDto>;

public sealed class GetStockTransferByIdQueryHandler(IStockTransferRepository transferRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetStockTransferByIdQuery, StockTransferDto>
{
    public async Task<StockTransferDto> Handle(GetStockTransferByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var transfer = await transferRepository.GetByIdAsync(request.StockTransferId, cancellationToken)
            ?? throw new EntityNotFoundException("StockTransfer", request.StockTransferId);

        transfer.EnsureBelongsToCompany(companyId);

        return transfer.ToDto();
    }
}
