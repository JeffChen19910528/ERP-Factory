using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerRepository = global::ERP.Modules.Customer.Domain.Customers.ICustomerRepository;

namespace ERP.Modules.Customer.Application.Customers.Commands.ArchiveCustomer;

public sealed record ArchiveCustomerCommand(Guid CustomerId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Customer";
    public string EntityName => "Customer";
    public string Action => "Archive";
    public string? EntityId => CustomerId.ToString();
}

public sealed class ArchiveCustomerCommandValidator : AbstractValidator<ArchiveCustomerCommand>
{
    public ArchiveCustomerCommandValidator() => RuleFor(x => x.CustomerId).NotEmpty();
}

public sealed class ArchiveCustomerCommandHandler(
    CustomerRepository customerRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchiveCustomerCommand>
{
    public async Task Handle(ArchiveCustomerCommand request, CancellationToken cancellationToken)
    {
        var customer = await customerRepository.GetByIdAsync(request.CustomerId, cancellationToken)
            ?? throw new EntityNotFoundException("Customer", request.CustomerId);

        customer.Archive(currentUser.UserId);
        customerRepository.Update(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
