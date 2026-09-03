using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerRepository = global::ERP.Modules.Customer.Domain.Customers.ICustomerRepository;

namespace ERP.Modules.Customer.Application.Customers.Commands.ChangeCreditLimit;

public sealed record ChangeCreditLimitCommand(Guid CustomerId, decimal NewCreditLimit) : ICommand, IAuditableCommand
{
    public string ModuleName => "Customer";
    public string EntityName => "Customer";
    public string Action => "ChangeCreditLimit";
    public string? EntityId => CustomerId.ToString();
}

public sealed class ChangeCreditLimitCommandValidator : AbstractValidator<ChangeCreditLimitCommand>
{
    public ChangeCreditLimitCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.NewCreditLimit).GreaterThanOrEqualTo(0);
    }
}

/// <summary>
/// Only Finance should own credit policy per knowledge/finance/accounting-principles.md and
/// knowledge/decision-tree/customer-credit-check.md ("Finance owns the decision") - this command
/// changes the stored limit value; the Permission.Customer.ChangeCreditLimit policy should be
/// restricted to Finance roles at the deployment/role-assignment level (Customer module has no way
/// to enforce which Role holds that permission).
/// </summary>
public sealed class ChangeCreditLimitCommandHandler(
    CustomerRepository customerRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ChangeCreditLimitCommand>
{
    public async Task Handle(ChangeCreditLimitCommand request, CancellationToken cancellationToken)
    {
        var customer = await customerRepository.GetByIdAsync(request.CustomerId, cancellationToken)
            ?? throw new EntityNotFoundException("Customer", request.CustomerId);

        customer.ChangeCreditLimit(request.NewCreditLimit, currentUser.UserId);
        customerRepository.Update(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
