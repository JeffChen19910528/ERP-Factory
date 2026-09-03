using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Supplier.Application.Suppliers.Dtos;
using ERP.Modules.Supplier.Application.Suppliers.Mapping;
using ERP.SharedKernel.Exceptions;
using MediatR;
using SupplierRepository = global::ERP.Modules.Supplier.Domain.Suppliers.ISupplierRepository;

namespace ERP.Modules.Supplier.Application.Suppliers.Queries.GetSupplierById;

public sealed record GetSupplierByIdQuery(Guid SupplierId) : IQuery<SupplierDto>;

public sealed class GetSupplierByIdQueryHandler(SupplierRepository supplierRepository)
    : IRequestHandler<GetSupplierByIdQuery, SupplierDto>
{
    public async Task<SupplierDto> Handle(GetSupplierByIdQuery request, CancellationToken cancellationToken)
    {
        var supplier = await supplierRepository.GetByIdAsync(request.SupplierId, cancellationToken)
            ?? throw new EntityNotFoundException("Supplier", request.SupplierId);

        return supplier.ToDto();
    }
}
