using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RfDevice.Application.Common.Ports;
using ERP.Modules.RfDevice.Application.ScanCommands.Services;
using ERP.Modules.RfDevice.Application.Sessions.Services;
using ERP.Modules.RfDevice.Domain.ScanCommands;
using ERP.Modules.RfDevice.Domain.Sessions;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using RfScanCommandAggregate = global::ERP.Modules.RfDevice.Domain.ScanCommands.RfScanCommand;

namespace ERP.Modules.RfDevice.Application.ScanCommands.Commands.SubmitScanCommand;

/// <summary>
/// Idempotent by (DeviceId, ClientScanId) - Business Rule 5, docs/specifications/usecases/core/
/// RfDeviceFoundation.md: resubmitting an already-processed ClientScanId (the exact scenario an Offline
/// Queue flush must tolerate) returns the existing RfScanCommand unchanged, never reprocessed.
/// </summary>
public sealed record SubmitScanCommandCommand(
    Guid DeviceId, Guid SessionId, Guid ClientScanId, string RawValue, RfScanSymbology Symbology, string? TargetEntityType,
    Guid? TargetEntityId = null) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "RfDevice";
    public string EntityName => "RfScanCommand";
    public string Action => "Submit";
    public string? EntityId => null;
}

public sealed class SubmitScanCommandCommandValidator : AbstractValidator<SubmitScanCommandCommand>
{
    public SubmitScanCommandCommandValidator()
    {
        RuleFor(x => x.DeviceId).NotEmpty();
        RuleFor(x => x.SessionId).NotEmpty();
        RuleFor(x => x.ClientScanId).NotEmpty();
        RuleFor(x => x.RawValue).NotEmpty();
    }
}

public sealed class SubmitScanCommandCommandHandler(
    IRfScanCommandRepository scanCommandRepository, IRfDeviceSessionRepository sessionRepository, IBarcodeService barcodeService,
    IUnitOfWork unitOfWork, IPublisher publisher, ICurrentUserContext currentUser) : IRequestHandler<SubmitScanCommandCommand, Guid>
{
    public async Task<Guid> Handle(SubmitScanCommandCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to submit a Scan Command.");

        var existing = await scanCommandRepository.GetByClientScanIdAsync(request.DeviceId, request.ClientScanId, cancellationToken);
        if (existing is not null)
        {
            return existing.Id;
        }

        var session = await sessionRepository.GetByIdAsync(request.SessionId, cancellationToken)
            ?? throw new EntityNotFoundException("RfDeviceSession", request.SessionId);

        session.EnsureBelongsToCompany(companyId);

        if (session.Status != RfDeviceSessionStatus.Active)
        {
            throw new BusinessRuleViolationException("RF_DEVICE_SESSION_NOT_ACTIVE", "A scan can only be submitted inside an Active Session.");
        }

        var scanCommand = RfScanCommandAggregate.Receive(
            currentUser.TenantId, companyId, request.DeviceId, request.SessionId, request.ClientScanId, request.RawValue,
            request.Symbology, request.TargetEntityType, request.TargetEntityId, currentUser.UserId);

        await ScanCommandParser.ParseAndTransitionAsync(scanCommand, request.Symbology, barcodeService, currentUser.UserId, cancellationToken);

        scanCommandRepository.Add(scanCommand);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await RfScanCommandDispatchPublisher.PublishIfDispatchedAsync(scanCommand, publisher, cancellationToken);

        return scanCommand.Id;
    }
}
