using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RfDevice.Application.Devices.Services;
using ERP.Modules.RfDevice.Domain.Devices;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.RfDevice.Application.Devices.Commands.UpdateDevice;

public sealed record UpdateDeviceCommand(Guid RfDeviceId, string? SerialNumber, string? Remark) : ICommand, IAuditableCommand
{
    public string ModuleName => "RfDevice";
    public string EntityName => "RfDevice";
    public string Action => "Update";
    public string? EntityId => RfDeviceId.ToString();
}

public sealed class UpdateDeviceCommandValidator : AbstractValidator<UpdateDeviceCommand>
{
    public UpdateDeviceCommandValidator() => RuleFor(x => x.RfDeviceId).NotEmpty();
}

public sealed class UpdateDeviceCommandHandler(IRfDeviceRepository deviceRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<UpdateDeviceCommand>
{
    public async Task Handle(UpdateDeviceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var device = await deviceRepository.GetByIdAsync(request.RfDeviceId, cancellationToken)
            ?? throw new EntityNotFoundException("RfDevice", request.RfDeviceId);

        device.EnsureBelongsToCompany(companyId);
        device.Update(request.SerialNumber, request.Remark, currentUser.UserId);

        deviceRepository.Update(device);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
