using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Bins.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using BinType = global::ERP.Modules.WarehouseManagement.Domain.Bins.BinType;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;

namespace ERP.Modules.WarehouseManagement.Application.Bins.Commands.UpdateBin;

public sealed record UpdateBinCommand(
    Guid BinId, BinType BinType, decimal? CapacityMaxQuantity, string? CapacityUnitOfMeasure, string? Remark)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "Bin";
    public string Action => "Update";
    public string? EntityId => BinId.ToString();
}

public sealed class UpdateBinCommandValidator : AbstractValidator<UpdateBinCommand>
{
    public UpdateBinCommandValidator()
    {
        RuleFor(x => x.BinId).NotEmpty();
        RuleFor(x => x.CapacityMaxQuantity).GreaterThan(0).When(x => x.CapacityMaxQuantity.HasValue);
    }
}

public sealed class UpdateBinCommandHandler(
    IBinRepository binRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<UpdateBinCommand>
{
    public async Task Handle(UpdateBinCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var bin = await binRepository.GetByIdAsync(request.BinId, cancellationToken)
            ?? throw new EntityNotFoundException("Bin", request.BinId);

        bin.EnsureBelongsToCompany(companyId);

        bin.Update(request.BinType, request.CapacityMaxQuantity, request.CapacityUnitOfMeasure, request.Remark, currentUser.UserId);

        binRepository.Update(bin);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
