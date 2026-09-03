using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Services;
using ERP.Modules.Purchase.Application.Rfqs.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using RfqAggregate = global::ERP.Modules.Purchase.Domain.Rfqs.Rfq;
using RfqLineInput = global::ERP.Modules.Purchase.Domain.Rfqs.RfqLineInput;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;

namespace ERP.Modules.Purchase.Application.Rfqs.Commands.ReviseRfq;

/// <summary>
/// NewExpirationDate is required rather than copied from the previous version: a superseded RFQ (Sent,
/// Closed, or Expired) may well already have an ExpirationDate in the past, which Rfq.Create's own
/// "must be in the future" guard would reject if blindly copied forward - the Purchase Officer must set a
/// fresh deadline for the revised solicitation.
/// </summary>
public sealed record ReviseRfqCommand(Guid RfqId, DateOnly NewExpirationDate) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "Rfq";
    public string Action => "Revise";
    public string? EntityId => RfqId.ToString();
}

public sealed class ReviseRfqCommandValidator : AbstractValidator<ReviseRfqCommand>
{
    public ReviseRfqCommandValidator()
    {
        RuleFor(x => x.RfqId).NotEmpty();
        RuleFor(x => x.NewExpirationDate).GreaterThan(DateOnly.FromDateTime(DateTime.UtcNow));
    }
}

/// <summary>
/// Application-layer orchestration (Architecture Notes' recommended approach, not a Domain-level
/// "copy constructor" factory): loads the previous Rfq, marks it superseded, then replays its
/// lines/source-requests/suppliers through the same public Create/InviteSupplier methods Create-time
/// population already uses - no second, parallel construction path inside the aggregate itself.
/// </summary>
public sealed class ReviseRfqCommandHandler(
    IRfqRepository rfqRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ReviseRfqCommand, Guid>
{
    public async Task<Guid> Handle(ReviseRfqCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var previous = await rfqRepository.GetByIdAsync(request.RfqId, cancellationToken)
            ?? throw new EntityNotFoundException("Rfq", request.RfqId);

        previous.EnsureBelongsToCompany(companyId);

        var asOf = DateOnly.FromDateTime(DateTime.UtcNow);
        previous.ApplyExpirationIfDue(asOf, currentUser.UserId);
        previous.MarkSupersededByRevision(currentUser.UserId);

        var newCode = RevisionCodeGenerator.NextCode(previous.Code);
        var sourceRequestIds = previous.SourceRequests.Select(s => s.PurchaseRequestId).ToArray();
        var lines = previous.Lines.Select(l => new RfqLineInput(l.ProductId, l.Description, l.Quantity, l.WarehouseId)).ToArray();

        var revision = RfqAggregate.Create(
            currentUser.TenantId, previous.CompanyId, newCode, request.NewExpirationDate, asOf, previous.Remark,
            sourceRequestIds, lines, currentUser.UserId, previousRfqId: previous.Id);

        foreach (var supplier in previous.Suppliers)
        {
            revision.InviteSupplier(supplier.SupplierId, DateTimeOffset.UtcNow, currentUser.UserId);
        }

        rfqRepository.Update(previous);
        rfqRepository.Add(revision);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return revision.Id;
    }
}
