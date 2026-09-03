using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.StockAdjustments.Dtos;
using ERP.Modules.Inventory.Application.StockAdjustments.Mapping;
using ERP.Modules.Inventory.Application.StockAdjustments.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using IStockAdjustmentRepository = global::ERP.Modules.Inventory.Domain.StockAdjustments.IStockAdjustmentRepository;

namespace ERP.Modules.Inventory.Application.StockAdjustments.Queries.GetStockAdjustmentById;

public sealed record GetStockAdjustmentByIdQuery(Guid StockAdjustmentId) : IQuery<StockAdjustmentDto>;

public sealed class GetStockAdjustmentByIdQueryHandler(IStockAdjustmentRepository adjustmentRepository, ICurrentUserContext currentUser)
    : IRequestHandler<GetStockAdjustmentByIdQuery, StockAdjustmentDto>
{
    public async Task<StockAdjustmentDto> Handle(GetStockAdjustmentByIdQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var adjustment = await adjustmentRepository.GetByIdAsync(request.StockAdjustmentId, cancellationToken)
            ?? throw new EntityNotFoundException("StockAdjustment", request.StockAdjustmentId);

        adjustment.EnsureBelongsToCompany(companyId);

        return adjustment.ToDto();
    }
}
