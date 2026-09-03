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

namespace ERP.Modules.Finance.Application.FixedAssets.Commands.TransferFixedAsset;

public sealed record TransferFixedAssetCommand(Guid FixedAssetId, string? ToLocation, Guid? ToDepartmentId, string? ToCustodianName, string? Reason)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "FixedAsset";
    public string Action => "Transfer";
    public string? EntityId => FixedAssetId.ToString();
}

public sealed class TransferFixedAssetCommandValidator : AbstractValidator<TransferFixedAssetCommand>
{
    public TransferFixedAssetCommandValidator() => RuleFor(x => x.FixedAssetId).NotEmpty();
}

public sealed class TransferFixedAssetCommandHandler(
    IFixedAssetRepository assetRepository, IDepartmentValidationService departmentValidationService, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<TransferFixedAssetCommand>
{
    public async Task Handle(TransferFixedAssetCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var asset = await assetRepository.GetByIdAsync(request.FixedAssetId, cancellationToken)
            ?? throw new EntityNotFoundException("FixedAsset", request.FixedAssetId);

        asset.EnsureBelongsToCompany(companyId);

        if (request.ToDepartmentId.HasValue)
        {
            var department = await departmentValidationService.GetAsync(request.ToDepartmentId.Value, cancellationToken);
            if (!department.Exists)
            {
                throw new DomainException("DEPARTMENT_NOT_FOUND", "The referenced Department does not exist.");
            }

            if (!department.IsActive)
            {
                throw new BusinessRuleViolationException("DEPARTMENT_NOT_ACTIVE", "Department must be Active.");
            }
        }

        asset.Transfer(request.ToLocation, request.ToDepartmentId, request.ToCustodianName, request.Reason, currentUser.UserId);

        assetRepository.Update(asset);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
