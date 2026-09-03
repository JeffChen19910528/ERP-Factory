using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using QuotationRepository = global::ERP.Modules.Sales.Domain.Quotations.IQuotationRepository;

namespace ERP.Modules.Sales.Application.Quotations.Commands.CancelQuotation;

public sealed record CancelQuotationCommand(Guid QuotationId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Quotation";
    public string Action => "Cancel";
    public string? EntityId => QuotationId.ToString();
}

public sealed class CancelQuotationCommandValidator : AbstractValidator<CancelQuotationCommand>
{
    public CancelQuotationCommandValidator() => RuleFor(x => x.QuotationId).NotEmpty();
}

public sealed class CancelQuotationCommandHandler(
    QuotationRepository quotationRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CancelQuotationCommand>
{
    public async Task Handle(CancelQuotationCommand request, CancellationToken cancellationToken)
    {
        var quotation = await quotationRepository.GetByIdAsync(request.QuotationId, cancellationToken)
            ?? throw new EntityNotFoundException("Quotation", request.QuotationId);

        quotation.Cancel(currentUser.UserId);
        quotationRepository.Update(quotation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
