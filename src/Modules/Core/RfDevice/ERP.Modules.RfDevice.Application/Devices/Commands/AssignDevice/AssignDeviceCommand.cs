using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RfDevice.Application.Devices.Services;
using ERP.Modules.RfDevice.Domain.Devices;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.RfDevice.Application.Devices.Commands.AssignDevice;

/// <summary>Either UserId or WarehouseId (or both) may be supplied - both are plain, unvalidated Guids
/// (Business Rule 8, docs/specifications/usecases/core/RfDeviceFoundation.md); RF never validates them
/// against Identity/MasterData Warehouse.</summary>
public sealed record AssignDeviceCommand(Guid RfDeviceId, Guid? UserId, Guid? WarehouseId) : ICommand, IAuditableCommand
{
    public string ModuleName => "RfDevice";
    public string EntityName => "RfDevice";
    public string Action => "Assign";
    public string? EntityId => RfDeviceId.ToString();
}

public sealed class AssignDeviceCommandValidator : AbstractValidator<AssignDeviceCommand>
{
    public AssignDeviceCommandValidator()
    {
        RuleFor(x => x.RfDeviceId).NotEmpty();
        RuleFor(x => x).Must(x => x.UserId.HasValue || x.WarehouseId.HasValue)
            .WithMessage("Either a UserId or a WarehouseId is required.");
    }
}

public sealed class AssignDeviceCommandHandler(IRfDeviceRepository deviceRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<AssignDeviceCommand>
{
    public async Task Handle(AssignDeviceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var device = await deviceRepository.GetByIdAsync(request.RfDeviceId, cancellationToken)
            ?? throw new EntityNotFoundException("RfDevice", request.RfDeviceId);

        device.EnsureBelongsToCompany(companyId);

        if (request.UserId.HasValue)
        {
            device.AssignToUser(request.UserId.Value, currentUser.UserId);
        }

        if (request.WarehouseId.HasValue)
        {
            device.AssignToWarehouse(request.WarehouseId.Value, currentUser.UserId);
        }

        deviceRepository.Update(device);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
