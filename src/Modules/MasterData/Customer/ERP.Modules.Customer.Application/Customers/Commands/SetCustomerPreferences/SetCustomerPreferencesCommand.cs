using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerRepository = global::ERP.Modules.Customer.Domain.Customers.ICustomerRepository;

namespace ERP.Modules.Customer.Application.Customers.Commands.SetCustomerPreferences;

public sealed record SetCustomerPreferencesCommand(Guid CustomerId, Guid? CurrencyId, Guid? WarehouseId, Guid? TaxProfileId)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Customer";
    public string EntityName => "Customer";
    public string Action => "SetPreferences";
    public string? EntityId => CustomerId.ToString();
}

public sealed class SetCustomerPreferencesCommandValidator : AbstractValidator<SetCustomerPreferencesCommand>
{
    public SetCustomerPreferencesCommandValidator() => RuleFor(x => x.CustomerId).NotEmpty();
}

public sealed class SetCustomerPreferencesCommandHandler(
    CustomerRepository customerRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SetCustomerPreferencesCommand>
{
    public async Task Handle(SetCustomerPreferencesCommand request, CancellationToken cancellationToken)
    {
        var customer = await customerRepository.GetByIdAsync(request.CustomerId, cancellationToken)
            ?? throw new EntityNotFoundException("Customer", request.CustomerId);

        customer.SetPreferences(request.CurrencyId, request.WarehouseId, request.TaxProfileId, currentUser.UserId);
        customerRepository.Update(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
