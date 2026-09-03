using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.SupplierQuotations.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ISupplierQuotationRepository = global::ERP.Modules.Purchase.Domain.SupplierQuotations.ISupplierQuotationRepository;

namespace ERP.Modules.Purchase.Application.SupplierQuotations.Commands.CancelSupplierQuotation;

public sealed record CancelSupplierQuotationCommand(Guid SupplierQuotationId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "SupplierQuotation";
    public string Action => "Cancel";
    public string? EntityId => SupplierQuotationId.ToString();
}

public sealed class CancelSupplierQuotationCommandValidator : AbstractValidator<CancelSupplierQuotationCommand>
{
    public CancelSupplierQuotationCommandValidator() => RuleFor(x => x.SupplierQuotationId).NotEmpty();
}

public sealed class CancelSupplierQuotationCommandHandler(
    ISupplierQuotationRepository supplierQuotationRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CancelSupplierQuotationCommand>
{
    public async Task Handle(CancelSupplierQuotationCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var quotation = await supplierQuotationRepository.GetByIdAsync(request.SupplierQuotationId, cancellationToken)
            ?? throw new EntityNotFoundException("SupplierQuotation", request.SupplierQuotationId);

        quotation.EnsureBelongsToCompany(companyId);
        quotation.ApplyExpirationIfDue(DateOnly.FromDateTime(DateTime.UtcNow), currentUser.UserId);
        quotation.Cancel(currentUser.UserId);

        supplierQuotationRepository.Update(quotation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
