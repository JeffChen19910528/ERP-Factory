using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RfDevice.Domain.Devices;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using RfDeviceAggregate = global::ERP.Modules.RfDevice.Domain.Devices.RfDevice;

namespace ERP.Modules.RfDevice.Application.Devices.Commands.RegisterDevice;

public sealed record RegisterDeviceCommand(string DeviceCode, RfDeviceType DeviceType, string? SerialNumber, string? Remark)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "RfDevice";
    public string EntityName => "RfDevice";
    public string Action => "Register";
    public string? EntityId => null;
}

public sealed class RegisterDeviceCommandValidator : AbstractValidator<RegisterDeviceCommand>
{
    public RegisterDeviceCommandValidator() => RuleFor(x => x.DeviceCode).NotEmpty();
}

public sealed class RegisterDeviceCommandHandler(IRfDeviceRepository deviceRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<RegisterDeviceCommand, Guid>
{
    public async Task<Guid> Handle(RegisterDeviceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to register a Device.");

        if (await deviceRepository.ExistsWithCodeAsync(companyId, request.DeviceCode, cancellationToken))
        {
            throw new BusinessRuleViolationException("RF_DEVICE_CODE_DUPLICATE", $"Device Code '{request.DeviceCode}' already exists.");
        }

        var device = RfDeviceAggregate.Register(currentUser.TenantId, companyId, request.DeviceCode, request.DeviceType, request.SerialNumber, request.Remark, currentUser.UserId);

        deviceRepository.Add(device);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return device.Id;
    }
}
