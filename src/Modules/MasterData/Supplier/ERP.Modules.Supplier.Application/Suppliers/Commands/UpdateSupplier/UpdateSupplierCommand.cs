using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SupplierRepository = global::ERP.Modules.Supplier.Domain.Suppliers.ISupplierRepository;

namespace ERP.Modules.Supplier.Application.Suppliers.Commands.UpdateSupplier;

public sealed record UpdateSupplierCommand(Guid SupplierId, string Name, string? ShortName, string? TaxNumber, string? BusinessNumber)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Supplier";
    public string EntityName => "Supplier";
    public string Action => "Update";
    public string? EntityId => SupplierId.ToString();
}

public sealed class UpdateSupplierCommandValidator : AbstractValidator<UpdateSupplierCommand>
{
    public UpdateSupplierCommandValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public sealed class UpdateSupplierCommandHandler(
    SupplierRepository supplierRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateSupplierCommand>
{
    public async Task Handle(UpdateSupplierCommand request, CancellationToken cancellationToken)
    {
        var supplier = await supplierRepository.GetByIdAsync(request.SupplierId, cancellationToken)
            ?? throw new EntityNotFoundException("Supplier", request.SupplierId);

        supplier.Update(request.Name, request.ShortName, request.TaxNumber, request.BusinessNumber, currentUser.UserId);
        supplierRepository.Update(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
