using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.Rfqs.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PurchaseRequestStatus = global::ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequestStatus;
using IPurchaseRequestRepository = global::ERP.Modules.Purchase.Domain.PurchaseRequests.IPurchaseRequestRepository;
using RfqAggregate = global::ERP.Modules.Purchase.Domain.Rfqs.Rfq;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;

namespace ERP.Modules.Purchase.Application.Rfqs.Commands.CreateRfq;

public sealed record CreateRfqCommand(
    IReadOnlyCollection<Guid> PurchaseRequestIds,
    DateOnly ExpirationDate,
    string? Remark) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "Rfq";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateRfqCommandValidator : AbstractValidator<CreateRfqCommand>
{
    public CreateRfqCommandValidator()
    {
        RuleFor(x => x.PurchaseRequestIds).NotEmpty();
        RuleFor(x => x.ExpirationDate).GreaterThan(DateOnly.FromDateTime(DateTime.UtcNow));
    }
}

/// <summary>
/// Every source Purchase Request must already be Approved and belong to the same Company (BA spec's
/// "Sourcing from Purchase Requests" rule). Lines are derived - never typed by hand - by
/// RfqLineDerivation.Derive, and Product/Warehouse are not re-validated a second time here since the
/// source Purchase Request's own Create already validated them (Architecture Notes).
/// </summary>
public sealed class CreateRfqCommandHandler(
    IRfqRepository rfqRepository,
    IPurchaseRequestRepository purchaseRequestRepository,
    IRfqNumberGenerator rfqNumberGenerator,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateRfqCommand, Guid>
{
    public async Task<Guid> Handle(CreateRfqCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create an RFQ.");

        var sourceLines = new List<Domain.PurchaseRequests.PurchaseRequestLine>();

        foreach (var purchaseRequestId in request.PurchaseRequestIds)
        {
            var purchaseRequest = await purchaseRequestRepository.GetByIdAsync(purchaseRequestId, cancellationToken)
                ?? throw new EntityNotFoundException("PurchaseRequest", purchaseRequestId);

            if (purchaseRequest.CompanyId != companyId)
            {
                throw new BusinessRuleViolationException("RFQ_SOURCE_REQUEST_COMPANY_MISMATCH", $"Purchase Request '{purchaseRequestId}' does not belong to this Company.");
            }

            if (purchaseRequest.Status != PurchaseRequestStatus.Approved)
            {
                throw new BusinessRuleViolationException("RFQ_SOURCE_REQUEST_NOT_APPROVED", $"Purchase Request '{purchaseRequestId}' must be Approved to be sourced into an RFQ.");
            }

            sourceLines.AddRange(purchaseRequest.Lines);
        }

        var lines = RfqLineDerivation.Derive(sourceLines);
        var code = await rfqNumberGenerator.NextAsync(companyId, cancellationToken);
        var asOf = DateOnly.FromDateTime(DateTime.UtcNow);

        var rfq = RfqAggregate.Create(
            currentUser.TenantId, companyId, code, request.ExpirationDate, asOf, request.Remark,
            request.PurchaseRequestIds, lines, currentUser.UserId);

        rfqRepository.Add(rfq);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return rfq.Id;
    }
}
