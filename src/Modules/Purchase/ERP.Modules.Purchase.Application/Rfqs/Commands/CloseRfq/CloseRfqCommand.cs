using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Rfqs.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;

namespace ERP.Modules.Purchase.Application.Rfqs.Commands.CloseRfq;

public sealed record CloseRfqCommand(Guid RfqId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "Rfq";
    public string Action => "Close";
    public string? EntityId => RfqId.ToString();
}

public sealed class CloseRfqCommandValidator : AbstractValidator<CloseRfqCommand>
{
    public CloseRfqCommandValidator() => RuleFor(x => x.RfqId).NotEmpty();
}

public sealed class CloseRfqCommandHandler(
    IRfqRepository rfqRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CloseRfqCommand>
{
    public async Task Handle(CloseRfqCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var rfq = await rfqRepository.GetByIdAsync(request.RfqId, cancellationToken)
            ?? throw new EntityNotFoundException("Rfq", request.RfqId);

        rfq.EnsureBelongsToCompany(companyId);
        rfq.ApplyExpirationIfDue(DateOnly.FromDateTime(DateTime.UtcNow), currentUser.UserId);
        rfq.Close(currentUser.UserId);

        rfqRepository.Update(rfq);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
