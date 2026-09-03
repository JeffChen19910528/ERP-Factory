using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SupplierRepository = global::ERP.Modules.Supplier.Domain.Suppliers.ISupplierRepository;
using SupplierAddressType = global::ERP.Modules.Supplier.Domain.Suppliers.SupplierAddressType;

namespace ERP.Modules.Supplier.Application.Suppliers.Commands.AddSupplierAddress;

public sealed record AddSupplierAddressCommand(
    Guid SupplierId,
    SupplierAddressType Type,
    string Line1,
    string? Line2,
    string City,
    string? State,
    string PostalCode,
    string CountryCode,
    bool IsPrimary) : ICommand, IAuditableCommand
{
    public string ModuleName => "Supplier";
    public string EntityName => "Supplier";
    public string Action => "AddAddress";
    public string? EntityId => SupplierId.ToString();
}

public sealed class AddSupplierAddressCommandValidator : AbstractValidator<AddSupplierAddressCommand>
{
    public AddSupplierAddressCommandValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.Line1).NotEmpty().MaximumLength(200);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PostalCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.CountryCode).NotEmpty().Length(2);
    }
}

public sealed class AddSupplierAddressCommandHandler(
    SupplierRepository supplierRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<AddSupplierAddressCommand>
{
    public async Task Handle(AddSupplierAddressCommand request, CancellationToken cancellationToken)
    {
        var supplier = await supplierRepository.GetByIdAsync(request.SupplierId, cancellationToken)
            ?? throw new EntityNotFoundException("Supplier", request.SupplierId);

        supplier.AddAddress(
            request.Type, request.Line1, request.Line2, request.City, request.State, request.PostalCode, request.CountryCode,
            request.IsPrimary, currentUser.UserId);

        supplierRepository.Update(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
