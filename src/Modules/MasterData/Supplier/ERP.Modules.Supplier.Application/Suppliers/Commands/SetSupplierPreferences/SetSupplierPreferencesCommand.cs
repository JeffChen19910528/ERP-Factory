using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SupplierRepository = global::ERP.Modules.Supplier.Domain.Suppliers.ISupplierRepository;

namespace ERP.Modules.Supplier.Application.Suppliers.Commands.SetSupplierPreferences;

public sealed record SetSupplierPreferencesCommand(Guid SupplierId, Guid? CurrencyId, Guid? TaxProfileId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Supplier";
    public string EntityName => "Supplier";
    public string Action => "SetPreferences";
    public string? EntityId => SupplierId.ToString();
}

public sealed class SetSupplierPreferencesCommandValidator : AbstractValidator<SetSupplierPreferencesCommand>
{
    public SetSupplierPreferencesCommandValidator() => RuleFor(x => x.SupplierId).NotEmpty();
}

public sealed class SetSupplierPreferencesCommandHandler(
    SupplierRepository supplierRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SetSupplierPreferencesCommand>
{
    public async Task Handle(SetSupplierPreferencesCommand request, CancellationToken cancellationToken)
    {
        var supplier = await supplierRepository.GetByIdAsync(request.SupplierId, cancellationToken)
            ?? throw new EntityNotFoundException("Supplier", request.SupplierId);

        supplier.SetPreferences(request.CurrencyId, request.TaxProfileId, currentUser.UserId);
        supplierRepository.Update(supplier);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
