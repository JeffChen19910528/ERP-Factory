using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerRepository = global::ERP.Modules.Customer.Domain.Customers.ICustomerRepository;

namespace ERP.Modules.Customer.Application.Customers.Commands.DeactivateCustomer;

public sealed record DeactivateCustomerCommand(Guid CustomerId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Customer";
    public string EntityName => "Customer";
    public string Action => "Deactivate";
    public string? EntityId => CustomerId.ToString();
}

public sealed class DeactivateCustomerCommandValidator : AbstractValidator<DeactivateCustomerCommand>
{
    public DeactivateCustomerCommandValidator() => RuleFor(x => x.CustomerId).NotEmpty();
}

public sealed class DeactivateCustomerCommandHandler(
    CustomerRepository customerRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeactivateCustomerCommand>
{
    public async Task Handle(DeactivateCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer = await customerRepository.GetByIdAsync(request.CustomerId, cancellationToken)
            ?? throw new EntityNotFoundException("Customer", request.CustomerId);

        customer.Deactivate(currentUser.UserId);
        customerRepository.Update(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
