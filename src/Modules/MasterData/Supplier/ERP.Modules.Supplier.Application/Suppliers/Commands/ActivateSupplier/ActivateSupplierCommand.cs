using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SupplierRepository = global::ERP.Modules.Supplier.Domain.Suppliers.ISupplierRepository;

namespace ERP.Modules.Supplier.Application.Suppliers.Commands.ActivateSupplier;

public sealed record ActivateSupplierCommand(Guid SupplierId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Supplier";
    public string EntityName => "Supplier";
    public string Action => "Activate";
    public string? EntityId => SupplierId.ToString();
}

public sealed class ActivateSupplierCommandValidator : AbstractValidator<ActivateSupplierCommand>
{
    public ActivateSupplierCommandValidator() => RuleFor(x => x.SupplierId).NotEmpty();
}

public sealed class ActivateSupplierCommandHandler(
    SupplierRepository supplierRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ActivateSupplierCommand>
{
    public async Task Handle(ActivateSupplierCommand request, CancellationToken cancellationToken)
    {
        var supplier = await supplierRepository.GetByIdAsync(request.SupplierId, cancellationToken)
            ?? throw new EntityNotFoundException("Supplier", request.SupplierId);

        supplier.Activate(currentUser.UserId);
        supplierRepository.Update(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
