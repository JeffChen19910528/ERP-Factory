using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Rfqs.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;

namespace ERP.Modules.Purchase.Application.Rfqs.Commands.CancelRfq;

public sealed record CancelRfqCommand(Guid RfqId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "Rfq";
    public string Action => "Cancel";
    public string? EntityId => RfqId.ToString();
}

public sealed class CancelRfqCommandValidator : AbstractValidator<CancelRfqCommand>
{
    public CancelRfqCommandValidator() => RuleFor(x => x.RfqId).NotEmpty();
}

public sealed class CancelRfqCommandHandler(
    IRfqRepository rfqRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CancelRfqCommand>
{
    public async Task Handle(CancelRfqCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var rfq = await rfqRepository.GetByIdAsync(request.RfqId, cancellationToken)
            ?? throw new EntityNotFoundException("Rfq", request.RfqId);

        rfq.EnsureBelongsToCompany(companyId);
        rfq.ApplyExpirationIfDue(DateOnly.FromDateTime(DateTime.UtcNow), currentUser.UserId);
        rfq.Cancel(currentUser.UserId);

        rfqRepository.Update(rfq);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
