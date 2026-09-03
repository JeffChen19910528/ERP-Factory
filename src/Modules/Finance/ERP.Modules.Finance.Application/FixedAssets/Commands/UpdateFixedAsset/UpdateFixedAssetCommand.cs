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

namespace ERP.Modules.Finance.Application.FixedAssets.Commands.UpdateFixedAsset;

public sealed record UpdateFixedAssetCommand(
    Guid FixedAssetId, string AssetName, Guid? WarehouseLocationId, string? LocationDescription, Guid? DepartmentId,
    string? CustodianName, string? Remark) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "FixedAsset";
    public string Action => "Update";
    public string? EntityId => FixedAssetId.ToString();
}

public sealed class UpdateFixedAssetCommandValidator : AbstractValidator<UpdateFixedAssetCommand>
{
    public UpdateFixedAssetCommandValidator()
    {
        RuleFor(x => x.FixedAssetId).NotEmpty();
        RuleFor(x => x.AssetName).NotEmpty();
    }
}

public sealed class UpdateFixedAssetCommandHandler(
    IFixedAssetRepository assetRepository, IDepartmentValidationService departmentValidationService, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateFixedAssetCommand>
{
    public async Task Handle(UpdateFixedAssetCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var asset = await assetRepository.GetByIdAsync(request.FixedAssetId, cancellationToken)
            ?? throw new EntityNotFoundException("FixedAsset", request.FixedAssetId);

        asset.EnsureBelongsToCompany(companyId);

        if (request.DepartmentId.HasValue)
        {
            var department = await departmentValidationService.GetAsync(request.DepartmentId.Value, cancellationToken);
            if (!department.Exists)
            {
                throw new DomainException("DEPARTMENT_NOT_FOUND", "The referenced Department does not exist.");
            }

            if (!department.IsActive)
            {
                throw new BusinessRuleViolationException("DEPARTMENT_NOT_ACTIVE", "Department must be Active.");
            }
        }

        asset.Update(
            request.AssetName, request.WarehouseLocationId, request.LocationDescription, request.DepartmentId, request.CustodianName,
            request.Remark, currentUser.UserId);

        assetRepository.Update(asset);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
