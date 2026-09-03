using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SupplierRepository = global::ERP.Modules.Supplier.Domain.Suppliers.ISupplierRepository;

namespace ERP.Modules.Supplier.Application.Suppliers.Commands.ChangePaymentTerm;

public sealed record ChangePaymentTermCommand(Guid SupplierId, int PaymentTermDays) : ICommand, IAuditableCommand
{
    public string ModuleName => "Supplier";
    public string EntityName => "Supplier";
    public string Action => "ChangePaymentTerm";
    public string? EntityId => SupplierId.ToString();
}

public sealed class ChangePaymentTermCommandValidator : AbstractValidator<ChangePaymentTermCommand>
{
    public ChangePaymentTermCommandValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.PaymentTermDays).GreaterThanOrEqualTo(0);
    }
}

public sealed class ChangePaymentTermCommandHandler(
    SupplierRepository supplierRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ChangePaymentTermCommand>
{
    public async Task Handle(ChangePaymentTermCommand request, CancellationToken cancellationToken)
    {
        var supplier = await supplierRepository.GetByIdAsync(request.SupplierId, cancellationToken)
            ?? throw new EntityNotFoundException("Supplier", request.SupplierId);

        supplier.ChangePaymentTerm(request.PaymentTermDays, currentUser.UserId);
        supplierRepository.Update(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
