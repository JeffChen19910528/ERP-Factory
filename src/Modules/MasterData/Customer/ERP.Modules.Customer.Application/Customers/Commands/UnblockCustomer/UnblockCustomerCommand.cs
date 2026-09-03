using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerRepository = global::ERP.Modules.Customer.Domain.Customers.ICustomerRepository;

namespace ERP.Modules.Customer.Application.Customers.Commands.UnblockCustomer;

public sealed record UnblockCustomerCommand(Guid CustomerId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Customer";
    public string EntityName => "Customer";
    public string Action => "Unblock";
    public string? EntityId => CustomerId.ToString();
}

public sealed class UnblockCustomerCommandValidator : AbstractValidator<UnblockCustomerCommand>
{
    public UnblockCustomerCommandValidator() => RuleFor(x => x.CustomerId).NotEmpty();
}

public sealed class UnblockCustomerCommandHandler(
    CustomerRepository customerRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UnblockCustomerCommand>
{
    public async Task Handle(UnblockCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer = await customerRepository.GetByIdAsync(request.CustomerId, cancellationToken)
            ?? throw new EntityNotFoundException("Customer", request.CustomerId);

        customer.Unblock(currentUser.UserId);
        customerRepository.Update(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
