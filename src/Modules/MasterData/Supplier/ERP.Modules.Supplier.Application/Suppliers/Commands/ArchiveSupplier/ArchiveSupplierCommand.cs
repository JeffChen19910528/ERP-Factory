using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SupplierRepository = global::ERP.Modules.Supplier.Domain.Suppliers.ISupplierRepository;

namespace ERP.Modules.Supplier.Application.Suppliers.Commands.ArchiveSupplier;

public sealed record ArchiveSupplierCommand(Guid SupplierId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Supplier";
    public string EntityName => "Supplier";
    public string Action => "Archive";
    public string? EntityId => SupplierId.ToString();
}

public sealed class ArchiveSupplierCommandValidator : AbstractValidator<ArchiveSupplierCommand>
{
    public ArchiveSupplierCommandValidator() => RuleFor(x => x.SupplierId).NotEmpty();
}

public sealed class ArchiveSupplierCommandHandler(
    SupplierRepository supplierRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchiveSupplierCommand>
{
    public async Task Handle(ArchiveSupplierCommand request, CancellationToken cancellationToken)
    {
        var supplier = await supplierRepository.GetByIdAsync(request.SupplierId, cancellationToken)
            ?? throw new EntityNotFoundException("Supplier", request.SupplierId);

        supplier.Archive(currentUser.UserId);
        supplierRepository.Update(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
