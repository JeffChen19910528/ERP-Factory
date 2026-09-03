using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SupplierRepository = global::ERP.Modules.Supplier.Domain.Suppliers.ISupplierRepository;

namespace ERP.Modules.Supplier.Application.Suppliers.Commands.UnblockSupplier;

public sealed record UnblockSupplierCommand(Guid SupplierId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Supplier";
    public string EntityName => "Supplier";
    public string Action => "Unblock";
    public string? EntityId => SupplierId.ToString();
}

public sealed class UnblockSupplierCommandValidator : AbstractValidator<UnblockSupplierCommand>
{
    public UnblockSupplierCommandValidator() => RuleFor(x => x.SupplierId).NotEmpty();
}

public sealed class UnblockSupplierCommandHandler(
    SupplierRepository supplierRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UnblockSupplierCommand>
{
    public async Task Handle(UnblockSupplierCommand request, CancellationToken cancellationToken)
    {
        var supplier = await supplierRepository.GetByIdAsync(request.SupplierId, cancellationToken)
            ?? throw new EntityNotFoundException("Supplier", request.SupplierId);

        supplier.Unblock(currentUser.UserId);
        supplierRepository.Update(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
