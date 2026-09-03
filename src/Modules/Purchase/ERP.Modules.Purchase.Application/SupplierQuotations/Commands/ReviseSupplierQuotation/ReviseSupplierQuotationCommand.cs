using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Services;
using ERP.Modules.Purchase.Application.SupplierQuotations.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SupplierQuotationAggregate = global::ERP.Modules.Purchase.Domain.SupplierQuotations.SupplierQuotation;
using SupplierQuotationLineInput = global::ERP.Modules.Purchase.Domain.SupplierQuotations.SupplierQuotationLineInput;
using ISupplierQuotationRepository = global::ERP.Modules.Purchase.Domain.SupplierQuotations.ISupplierQuotationRepository;

namespace ERP.Modules.Purchase.Application.SupplierQuotations.Commands.ReviseSupplierQuotation;

/// <summary>
/// NewValidUntil is required rather than copied from the previous version - a superseded quotation
/// (Submitted/Accepted/Rejected/Expired) may already have a ValidUntil in the past, which Create's own
/// "must be in the future" guard would reject if blindly copied forward - mirrors ReviseRfqCommand exactly.
/// </summary>
public sealed record ReviseSupplierQuotationCommand(Guid SupplierQuotationId, DateOnly NewValidUntil) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "SupplierQuotation";
    public string Action => "Revise";
    public string? EntityId => SupplierQuotationId.ToString();
}

public sealed class ReviseSupplierQuotationCommandValidator : AbstractValidator<ReviseSupplierQuotationCommand>
{
    public ReviseSupplierQuotationCommandValidator()
    {
        RuleFor(x => x.SupplierQuotationId).NotEmpty();
        RuleFor(x => x.NewValidUntil).GreaterThan(DateOnly.FromDateTime(DateTime.UtcNow));
    }
}

/// <summary>
/// Application-layer orchestration, identical shape to ReviseRfqCommandHandler: loads the previous
/// SupplierQuotation, marks it superseded, then replays its lines/header through the ordinary Create
/// factory - no second, parallel construction path inside the aggregate itself.
/// </summary>
public sealed class ReviseSupplierQuotationCommandHandler(
    ISupplierQuotationRepository supplierQuotationRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ReviseSupplierQuotationCommand, Guid>
{
    public async Task<Guid> Handle(ReviseSupplierQuotationCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var previous = await supplierQuotationRepository.GetByIdAsync(request.SupplierQuotationId, cancellationToken)
            ?? throw new EntityNotFoundException("SupplierQuotation", request.SupplierQuotationId);

        previous.EnsureBelongsToCompany(companyId);

        var asOf = DateOnly.FromDateTime(DateTime.UtcNow);
        previous.ApplyExpirationIfDue(asOf, currentUser.UserId);
        previous.MarkSupersededByRevision(currentUser.UserId);

        var newCode = RevisionCodeGenerator.NextCode(previous.Code);
        var lines = previous.Lines
            .Select(l => new SupplierQuotationLineInput(l.ProductId, l.Quantity, l.UnitPrice, l.DiscountPercentage, l.TaxProfileId))
            .ToArray();

        var revision = SupplierQuotationAggregate.Create(
            currentUser.TenantId, previous.CompanyId, newCode, previous.RfqId, previous.SupplierId, previous.CurrencyId,
            previous.ExchangeRate, request.NewValidUntil, asOf, previous.DeliveryLeadTimeDays, previous.Incoterms,
            previous.PaymentTerms, previous.Remark, lines, currentUser.UserId, previousSupplierQuotationId: previous.Id);

        supplierQuotationRepository.Update(previous);
        supplierQuotationRepository.Add(revision);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return revision.Id;
    }
}
