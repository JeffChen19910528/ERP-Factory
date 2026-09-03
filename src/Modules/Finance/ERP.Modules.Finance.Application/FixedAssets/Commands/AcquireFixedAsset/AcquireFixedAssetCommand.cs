using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;

namespace ERP.Modules.Finance.Application.FixedAssets.Commands.AcquireFixedAsset;

public sealed record AcquireFixedAssetCommand(
    Guid FixedAssetId, DateOnly AcquisitionDate, decimal AcquisitionCost, Guid? SupplierId, Guid? SupplierInvoiceId, Guid CurrencyId)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "FixedAsset";
    public string Action => "Acquire";
    public string? EntityId => FixedAssetId.ToString();
}

public sealed class AcquireFixedAssetCommandValidator : AbstractValidator<AcquireFixedAssetCommand>
{
    public AcquireFixedAssetCommandValidator()
    {
        RuleFor(x => x.FixedAssetId).NotEmpty();
        RuleFor(x => x.AcquisitionCost).GreaterThan(0);
        RuleFor(x => x.CurrencyId).NotEmpty();
    }
}

public sealed class AcquireFixedAssetCommandHandler(
    IFixedAssetRepository assetRepository, ISupplierValidationService supplierValidationService, ICurrencyValidationService currencyValidationService,
    IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<AcquireFixedAssetCommand>
{
    public async Task Handle(AcquireFixedAssetCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var asset = await assetRepository.GetByIdAsync(request.FixedAssetId, cancellationToken)
            ?? throw new EntityNotFoundException("FixedAsset", request.FixedAssetId);

        asset.EnsureBelongsToCompany(companyId);

        if (request.SupplierId.HasValue)
        {
            var supplier = await supplierValidationService.GetAsync(request.SupplierId.Value, cancellationToken);
            if (!supplier.Exists)
            {
                throw new DomainException("SUPPLIER_NOT_FOUND", "The referenced Supplier does not exist.");
            }

            if (!supplier.IsActive)
            {
                throw new BusinessRuleViolationException("SUPPLIER_NOT_ACTIVE", "Supplier must be Active.");
            }
        }

        var currency = await currencyValidationService.GetAsync(request.CurrencyId, cancellationToken);
        if (!currency.Exists)
        {
            throw new DomainException("CURRENCY_NOT_FOUND", "The referenced Currency does not exist.");
        }

        if (!currency.IsActive)
        {
            throw new BusinessRuleViolationException("CURRENCY_NOT_ACTIVE", "Currency must be Active.");
        }

        asset.Acquire(request.AcquisitionDate, request.AcquisitionCost, request.SupplierId, request.SupplierInvoiceId, request.CurrencyId, currentUser.UserId);

        assetRepository.Update(asset);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
