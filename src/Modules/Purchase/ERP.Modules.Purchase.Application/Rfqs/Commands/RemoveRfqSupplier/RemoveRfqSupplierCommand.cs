using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Rfqs.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;

namespace ERP.Modules.Purchase.Application.Rfqs.Commands.RemoveRfqSupplier;

public sealed record RemoveRfqSupplierCommand(Guid RfqId, Guid SupplierId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "Rfq";
    public string Action => "Invite";
    public string? EntityId => RfqId.ToString();
}

public sealed class RemoveRfqSupplierCommandValidator : AbstractValidator<RemoveRfqSupplierCommand>
{
    public RemoveRfqSupplierCommandValidator()
    {
        RuleFor(x => x.RfqId).NotEmpty();
        RuleFor(x => x.SupplierId).NotEmpty();
    }
}

public sealed class RemoveRfqSupplierCommandHandler(
    IRfqRepository rfqRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<RemoveRfqSupplierCommand>
{
    public async Task Handle(RemoveRfqSupplierCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var rfq = await rfqRepository.GetByIdAsync(request.RfqId, cancellationToken)
            ?? throw new EntityNotFoundException("Rfq", request.RfqId);

        rfq.EnsureBelongsToCompany(companyId);
        rfq.ApplyExpirationIfDue(DateOnly.FromDateTime(DateTime.UtcNow), currentUser.UserId);
        rfq.RemoveSupplier(request.SupplierId, currentUser.UserId);

        rfqRepository.Update(rfq);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
