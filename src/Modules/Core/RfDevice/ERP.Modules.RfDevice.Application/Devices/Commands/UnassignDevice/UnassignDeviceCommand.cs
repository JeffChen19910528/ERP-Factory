using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RfDevice.Application.Devices.Services;
using ERP.Modules.RfDevice.Domain.Devices;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.RfDevice.Application.Devices.Commands.UnassignDevice;

public sealed record UnassignDeviceCommand(Guid RfDeviceId) : ICommand, IAuditableCommand
{
    public string ModuleName => "RfDevice";
    public string EntityName => "RfDevice";
    public string Action => "Unassign";
    public string? EntityId => RfDeviceId.ToString();
}

public sealed class UnassignDeviceCommandValidator : AbstractValidator<UnassignDeviceCommand>
{
    public UnassignDeviceCommandValidator() => RuleFor(x => x.RfDeviceId).NotEmpty();
}

public sealed class UnassignDeviceCommandHandler(IRfDeviceRepository deviceRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<UnassignDeviceCommand>
{
    public async Task Handle(UnassignDeviceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var device = await deviceRepository.GetByIdAsync(request.RfDeviceId, cancellationToken)
            ?? throw new EntityNotFoundException("RfDevice", request.RfDeviceId);

        device.EnsureBelongsToCompany(companyId);
        device.Unassign(currentUser.UserId);

        deviceRepository.Update(device);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
