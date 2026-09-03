using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CustomerRepository = global::ERP.Modules.Customer.Domain.Customers.ICustomerRepository;
using CreditRating = global::ERP.Modules.Customer.Domain.Customers.CreditRating;

namespace ERP.Modules.Customer.Application.Customers.Commands.ChangeCreditRating;

public sealed record ChangeCreditRatingCommand(Guid CustomerId, CreditRating NewRating) : ICommand, IAuditableCommand
{
    public string ModuleName => "Customer";
    public string EntityName => "Customer";
    public string Action => "ChangeCreditRating";
    public string? EntityId => CustomerId.ToString();
}

public sealed class ChangeCreditRatingCommandValidator : AbstractValidator<ChangeCreditRatingCommand>
{
    public ChangeCreditRatingCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.NewRating).IsInEnum();
    }
}

public sealed class ChangeCreditRatingCommandHandler(
    CustomerRepository customerRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ChangeCreditRatingCommand>
{
    public async Task Handle(ChangeCreditRatingCommand request, CancellationToken cancellationToken)
    {
        var customer = await customerRepository.GetByIdAsync(request.CustomerId, cancellationToken)
            ?? throw new EntityNotFoundException("Customer", request.CustomerId);

        customer.ChangeCreditRating(request.NewRating, currentUser.UserId);
        customerRepository.Update(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
