using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RfDevice.Application.Devices.Services;
using ERP.Modules.RfDevice.Domain.Devices;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.RfDevice.Application.Devices.Commands.DeactivateDevice;

public sealed record DeactivateDeviceCommand(Guid RfDeviceId) : ICommand, IAuditableCommand
{
    public string ModuleName => "RfDevice";
    public string EntityName => "RfDevice";
    public string Action => "Deactivate";
    public string? EntityId => RfDeviceId.ToString();
}

public sealed class DeactivateDeviceCommandValidator : AbstractValidator<DeactivateDeviceCommand>
{
    public DeactivateDeviceCommandValidator() => RuleFor(x => x.RfDeviceId).NotEmpty();
}

public sealed class DeactivateDeviceCommandHandler(IRfDeviceRepository deviceRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<DeactivateDeviceCommand>
{
    public async Task Handle(DeactivateDeviceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var device = await deviceRepository.GetByIdAsync(request.RfDeviceId, cancellationToken)
            ?? throw new EntityNotFoundException("RfDevice", request.RfDeviceId);

        device.EnsureBelongsToCompany(companyId);
        device.Deactivate(currentUser.UserId);

        deviceRepository.Update(device);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
