using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RfDevice.Application.Sessions.Services;
using ERP.Modules.RfDevice.Domain.Sessions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.RfDevice.Application.Sessions.Commands.RecordHeartbeat;

public sealed record RecordHeartbeatCommand(Guid SessionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "RfDevice";
    public string EntityName => "RfDeviceSession";
    public string Action => "Heartbeat";
    public string? EntityId => SessionId.ToString();
}

public sealed class RecordHeartbeatCommandValidator : AbstractValidator<RecordHeartbeatCommand>
{
    public RecordHeartbeatCommandValidator() => RuleFor(x => x.SessionId).NotEmpty();
}

public sealed class RecordHeartbeatCommandHandler(IRfDeviceSessionRepository sessionRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<RecordHeartbeatCommand>
{
    public async Task Handle(RecordHeartbeatCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var session = await sessionRepository.GetByIdAsync(request.SessionId, cancellationToken)
            ?? throw new EntityNotFoundException("RfDeviceSession", request.SessionId);

        session.EnsureBelongsToCompany(companyId);
        session.RecordHeartbeat(DateTimeOffset.UtcNow, currentUser.UserId);

        sessionRepository.Update(session);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
