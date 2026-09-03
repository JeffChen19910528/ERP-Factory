using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Rfqs.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;

namespace ERP.Modules.Purchase.Application.Rfqs.Commands.SendRfq;

public sealed record SendRfqCommand(Guid RfqId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "Rfq";
    public string Action => "Send";
    public string? EntityId => RfqId.ToString();
}

public sealed class SendRfqCommandValidator : AbstractValidator<SendRfqCommand>
{
    public SendRfqCommandValidator() => RuleFor(x => x.RfqId).NotEmpty();
}

public sealed class SendRfqCommandHandler(
    IRfqRepository rfqRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<SendRfqCommand>
{
    public async Task Handle(SendRfqCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var rfq = await rfqRepository.GetByIdAsync(request.RfqId, cancellationToken)
            ?? throw new EntityNotFoundException("Rfq", request.RfqId);

        rfq.EnsureBelongsToCompany(companyId);
        rfq.ApplyExpirationIfDue(DateOnly.FromDateTime(DateTime.UtcNow), currentUser.UserId);
        rfq.Send(currentUser.UserId);

        rfqRepository.Update(rfq);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
