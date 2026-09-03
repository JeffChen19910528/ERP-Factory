using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerRepository = global::ERP.Modules.Customer.Domain.Customers.ICustomerRepository;

namespace ERP.Modules.Customer.Application.Customers.Commands.ActivateCustomer;

public sealed record ActivateCustomerCommand(Guid CustomerId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Customer";
    public string EntityName => "Customer";
    public string Action => "Activate";
    public string? EntityId => CustomerId.ToString();
}

public sealed class ActivateCustomerCommandValidator : AbstractValidator<ActivateCustomerCommand>
{
    public ActivateCustomerCommandValidator() => RuleFor(x => x.CustomerId).NotEmpty();
}

public sealed class ActivateCustomerCommandHandler(
    CustomerRepository customerRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ActivateCustomerCommand>
{
    public async Task Handle(ActivateCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer = await customerRepository.GetByIdAsync(request.CustomerId, cancellationToken)
            ?? throw new EntityNotFoundException("Customer", request.CustomerId);

        customer.Activate(currentUser.UserId);
        customerRepository.Update(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
