using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RfDevice.Domain.Sessions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentValidation;
using MediatR;

namespace ERP.Modules.RfDevice.Application.Sessions.Commands.LoginDevice;

/// <summary>Always ends any prior Active Session for the same Device first (Business Rule 2,
/// docs/specifications/usecases/core/RfDeviceFoundation.md) - a Device can have at most one Active Session
/// at a time.</summary>
public sealed record LoginDeviceCommand(Guid DeviceId, Guid UserId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "RfDevice";
    public string EntityName => "RfDeviceSession";
    public string Action => "Login";
    public string? EntityId => null;
}

public sealed class LoginDeviceCommandValidator : AbstractValidator<LoginDeviceCommand>
{
    public LoginDeviceCommandValidator()
    {
        RuleFor(x => x.DeviceId).NotEmpty();
        RuleFor(x => x.UserId).NotEmpty();
    }
}

public sealed class LoginDeviceCommandHandler(IRfDeviceSessionRepository sessionRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<LoginDeviceCommand, Guid>
{
    public async Task<Guid> Handle(LoginDeviceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to log in a Device.");

        var now = DateTimeOffset.UtcNow;

        var existingActive = await sessionRepository.GetActiveByDeviceIdAsync(request.DeviceId, cancellationToken);
        if (existingActive is not null)
        {
            existingActive.End(currentUser.UserId, now);
            sessionRepository.Update(existingActive);
        }

        var session = RfDeviceSession.Login(currentUser.TenantId, companyId, request.DeviceId, request.UserId, now, currentUser.UserId);

        sessionRepository.Add(session);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return session.Id;
    }
}
