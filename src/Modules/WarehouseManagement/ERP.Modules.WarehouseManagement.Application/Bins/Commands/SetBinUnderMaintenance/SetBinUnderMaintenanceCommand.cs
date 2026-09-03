using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Bins.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;

namespace ERP.Modules.WarehouseManagement.Application.Bins.Commands.SetBinUnderMaintenance;

public sealed record SetBinUnderMaintenanceCommand(Guid BinId) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "Bin";
    public string Action => "SetUnderMaintenance";
    public string? EntityId => BinId.ToString();
}

public sealed class SetBinUnderMaintenanceCommandValidator : AbstractValidator<SetBinUnderMaintenanceCommand>
{
    public SetBinUnderMaintenanceCommandValidator() => RuleFor(x => x.BinId).NotEmpty();
}

public sealed class SetBinUnderMaintenanceCommandHandler(
    IBinRepository binRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<SetBinUnderMaintenanceCommand>
{
    public async Task Handle(SetBinUnderMaintenanceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var bin = await binRepository.GetByIdAsync(request.BinId, cancellationToken)
            ?? throw new EntityNotFoundException("Bin", request.BinId);

        bin.EnsureBelongsToCompany(companyId);
        bin.SetUnderMaintenance(currentUser.UserId);

        binRepository.Update(bin);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
