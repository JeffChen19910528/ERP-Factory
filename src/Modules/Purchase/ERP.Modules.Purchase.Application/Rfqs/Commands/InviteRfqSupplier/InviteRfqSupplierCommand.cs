using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.Rfqs.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;

namespace ERP.Modules.Purchase.Application.Rfqs.Commands.InviteRfqSupplier;

public sealed record InviteRfqSupplierCommand(Guid RfqId, Guid SupplierId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "Rfq";
    public string Action => "Invite";
    public string? EntityId => RfqId.ToString();
}

public sealed class InviteRfqSupplierCommandValidator : AbstractValidator<InviteRfqSupplierCommand>
{
    public InviteRfqSupplierCommandValidator()
    {
        RuleFor(x => x.RfqId).NotEmpty();
        RuleFor(x => x.SupplierId).NotEmpty();
    }
}

public sealed class InviteRfqSupplierCommandHandler(
    IRfqRepository rfqRepository,
    ISupplierValidationService supplierValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<InviteRfqSupplierCommand>
{
    public async Task Handle(InviteRfqSupplierCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var rfq = await rfqRepository.GetByIdAsync(request.RfqId, cancellationToken)
            ?? throw new EntityNotFoundException("Rfq", request.RfqId);

        rfq.EnsureBelongsToCompany(companyId);
        rfq.ApplyExpirationIfDue(DateOnly.FromDateTime(DateTime.UtcNow), currentUser.UserId);

        var supplier = await supplierValidationService.GetAsync(request.SupplierId, cancellationToken);
        if (!supplier.Exists)
        {
            throw new DomainException("SUPPLIER_NOT_FOUND", "The referenced Supplier does not exist.");
        }

        if (!supplier.IsActive)
        {
            throw new BusinessRuleViolationException("SUPPLIER_NOT_ACTIVE", "Supplier must be Active to be invited to an RFQ.");
        }

        rfq.InviteSupplier(request.SupplierId, DateTimeOffset.UtcNow, currentUser.UserId);

        rfqRepository.Update(rfq);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
