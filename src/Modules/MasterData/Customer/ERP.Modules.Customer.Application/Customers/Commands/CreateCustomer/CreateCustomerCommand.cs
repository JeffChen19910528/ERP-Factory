using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerAggregate = global::ERP.Modules.Customer.Domain.Customers.Customer;
using CustomerRepository = global::ERP.Modules.Customer.Domain.Customers.ICustomerRepository;
using CustomerType = global::ERP.Modules.Customer.Domain.Customers.CustomerType;
using CustomerCategory = global::ERP.Modules.Customer.Domain.Customers.CustomerCategory;

namespace ERP.Modules.Customer.Application.Customers.Commands.CreateCustomer;

public sealed record CreateCustomerCommand(string Code, string Name, CustomerType Type, CustomerCategory Category)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Customer";
    public string EntityName => "Customer";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateCustomerCommandValidator : AbstractValidator<CreateCustomerCommand>
{
    public CreateCustomerCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.Category).IsInEnum();
    }
}

public sealed class CreateCustomerCommandHandler(
    CustomerRepository customerRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateCustomerCommand, Guid>
{
    public async Task<Guid> Handle(CreateCustomerCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Customer.");

        if (await customerRepository.CodeExistsAsync(companyId, request.Code, cancellationToken))
        {
            throw new DomainException("CUSTOMER_CODE_TAKEN", $"Customer code '{request.Code}' already exists in this company.");
        }

        var customer = CustomerAggregate.Create(
            currentUser.TenantId, companyId, request.Code, request.Name, request.Type, request.Category, currentUser.UserId);

        customerRepository.Add(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return customer.Id;
    }
}
