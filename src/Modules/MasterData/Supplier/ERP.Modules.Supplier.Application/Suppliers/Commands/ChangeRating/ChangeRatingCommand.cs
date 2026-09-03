using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SupplierRepository = global::ERP.Modules.Supplier.Domain.Suppliers.ISupplierRepository;
using SupplierRating = global::ERP.Modules.Supplier.Domain.Suppliers.SupplierRating;

namespace ERP.Modules.Supplier.Application.Suppliers.Commands.ChangeRating;

public sealed record ChangeRatingCommand(Guid SupplierId, SupplierRating NewRating) : ICommand, IAuditableCommand
{
    public string ModuleName => "Supplier";
    public string EntityName => "Supplier";
    public string Action => "ChangeRating";
    public string? EntityId => SupplierId.ToString();
}

public sealed class ChangeRatingCommandValidator : AbstractValidator<ChangeRatingCommand>
{
    public ChangeRatingCommandValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.NewRating).IsInEnum();
    }
}

public sealed class ChangeRatingCommandHandler(
    SupplierRepository supplierRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ChangeRatingCommand>
{
    public async Task Handle(ChangeRatingCommand request, CancellationToken cancellationToken)
    {
        var supplier = await supplierRepository.GetByIdAsync(request.SupplierId, cancellationToken)
            ?? throw new EntityNotFoundException("Supplier", request.SupplierId);

        supplier.ChangeRating(request.NewRating, currentUser.UserId);
        supplierRepository.Update(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
