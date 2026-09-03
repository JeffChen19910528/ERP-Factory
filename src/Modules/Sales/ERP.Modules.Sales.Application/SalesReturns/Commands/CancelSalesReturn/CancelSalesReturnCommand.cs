using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesReturnRepository = global::ERP.Modules.Sales.Domain.SalesReturns.ISalesReturnRepository;

namespace ERP.Modules.Sales.Application.SalesReturns.Commands.CancelSalesReturn;

public sealed record CancelSalesReturnCommand(Guid SalesReturnId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "SalesReturn";
    public string Action => "Cancel";
    public string? EntityId => SalesReturnId.ToString();
}

public sealed class CancelSalesReturnCommandValidator : AbstractValidator<CancelSalesReturnCommand>
{
    public CancelSalesReturnCommandValidator() => RuleFor(x => x.SalesReturnId).NotEmpty();
}

public sealed class CancelSalesReturnCommandHandler(
    SalesReturnRepository salesReturnRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CancelSalesReturnCommand>
{
    public async Task Handle(CancelSalesReturnCommand request, CancellationToken cancellationToken)
    {
        var salesReturn = await salesReturnRepository.GetByIdAsync(request.SalesReturnId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesReturn", request.SalesReturnId);

        salesReturn.Cancel(currentUser.UserId);
        salesReturnRepository.Update(salesReturn);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
