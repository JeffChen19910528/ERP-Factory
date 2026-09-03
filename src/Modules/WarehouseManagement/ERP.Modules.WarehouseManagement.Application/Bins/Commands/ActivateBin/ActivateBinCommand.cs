using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Bins.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;

namespace ERP.Modules.WarehouseManagement.Application.Bins.Commands.ActivateBin;

public sealed record ActivateBinCommand(Guid BinId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "Bin";
    public string Action => "Activate";
    public string? EntityId => BinId.ToString();
}

public sealed class ActivateBinCommandValidator : AbstractValidator<ActivateBinCommand>
{
    public ActivateBinCommandValidator() => RuleFor(x => x.BinId).NotEmpty();
}

public sealed class ActivateBinCommandHandler(
    IBinRepository binRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ActivateBinCommand>
{
    public async Task Handle(ActivateBinCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var bin = await binRepository.GetByIdAsync(request.BinId, cancellationToken)
            ?? throw new EntityNotFoundException("Bin", request.BinId);

        bin.EnsureBelongsToCompany(companyId);
        bin.Activate(currentUser.UserId);

        binRepository.Update(bin);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
