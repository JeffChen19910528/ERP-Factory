using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerRepository = global::ERP.Modules.Customer.Domain.Customers.ICustomerRepository;
using CustomerAddressType = global::ERP.Modules.Customer.Domain.Customers.CustomerAddressType;

namespace ERP.Modules.Customer.Application.Customers.Commands.AddCustomerAddress;

public sealed record AddCustomerAddressCommand(
    Guid CustomerId,
    CustomerAddressType Type,
    string Line1,
    string? Line2,
    string City,
    string? State,
    string PostalCode,
    string CountryCode,
    bool IsPrimary) : ICommand, IAuditableCommand
{
    public string ModuleName => "Customer";
    public string EntityName => "Customer";
    public string Action => "AddAddress";
    public string? EntityId => CustomerId.ToString();
}

public sealed class AddCustomerAddressCommandValidator : AbstractValidator<AddCustomerAddressCommand>
{
    public AddCustomerAddressCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Line1).NotEmpty().MaximumLength(200);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PostalCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.CountryCode).NotEmpty().Length(2);
    }
}

public sealed class AddCustomerAddressCommandHandler(
    CustomerRepository customerRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<AddCustomerAddressCommand>
{
    public async Task Handle(AddCustomerAddressCommand request, CancellationToken cancellationToken)
    {
        var customer = await customerRepository.GetByIdAsync(request.CustomerId, cancellationToken)
            ?? throw new EntityNotFoundException("Customer", request.CustomerId);

        customer.AddAddress(
            request.Type, request.Line1, request.Line2, request.City, request.State, request.PostalCode, request.CountryCode,
            request.IsPrimary, currentUser.UserId);

        customerRepository.Update(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
