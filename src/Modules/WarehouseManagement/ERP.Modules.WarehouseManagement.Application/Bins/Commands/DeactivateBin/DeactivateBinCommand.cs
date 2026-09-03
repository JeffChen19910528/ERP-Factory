using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Bins.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;

namespace ERP.Modules.WarehouseManagement.Application.Bins.Commands.DeactivateBin;

public sealed record DeactivateBinCommand(Guid BinId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "Bin";
    public string Action => "Deactivate";
    public string? EntityId => BinId.ToString();
}

public sealed class DeactivateBinCommandValidator : AbstractValidator<DeactivateBinCommand>
{
    public DeactivateBinCommandValidator() => RuleFor(x => x.BinId).NotEmpty();
}

public sealed class DeactivateBinCommandHandler(
    IBinRepository binRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<DeactivateBinCommand>
{
    public async Task Handle(DeactivateBinCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var bin = await binRepository.GetByIdAsync(request.BinId, cancellationToken)
            ?? throw new EntityNotFoundException("Bin", request.BinId);

        bin.EnsureBelongsToCompany(companyId);
        bin.Deactivate(currentUser.UserId);

        binRepository.Update(bin);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
