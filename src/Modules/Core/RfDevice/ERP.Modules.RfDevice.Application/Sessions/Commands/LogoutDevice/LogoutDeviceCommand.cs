using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RfDevice.Application.Sessions.Services;
using ERP.Modules.RfDevice.Domain.Sessions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.RfDevice.Application.Sessions.Commands.LogoutDevice;

public sealed record LogoutDeviceCommand(Guid SessionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "RfDevice";
    public string EntityName => "RfDeviceSession";
    public string Action => "Logout";
    public string? EntityId => SessionId.ToString();
}

public sealed class LogoutDeviceCommandValidator : AbstractValidator<LogoutDeviceCommand>
{
    public LogoutDeviceCommandValidator() => RuleFor(x => x.SessionId).NotEmpty();
}

public sealed class LogoutDeviceCommandHandler(IRfDeviceSessionRepository sessionRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<LogoutDeviceCommand>
{
    public async Task Handle(LogoutDeviceCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var session = await sessionRepository.GetByIdAsync(request.SessionId, cancellationToken)
            ?? throw new EntityNotFoundException("RfDeviceSession", request.SessionId);

        session.EnsureBelongsToCompany(companyId);
        session.End(currentUser.UserId, DateTimeOffset.UtcNow);

        sessionRepository.Update(session);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
