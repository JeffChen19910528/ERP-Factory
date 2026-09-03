using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.RfDevice.Application.Common.Ports;
using ERP.Modules.RfDevice.Application.ScanCommands.Dtos;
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

namespace ERP.Modules.RfDevice.Application.ScanCommands.Commands.SyncScanCommands;

public sealed record SyncScanCommandItem(
    Guid ClientScanId, string RawValue, RfScanSymbology Symbology, string? TargetEntityType, Guid? TargetEntityId = null);

/// <summary>
/// The Offline Queue flush (Business Rule 10, docs/specifications/usecases/core/RfDeviceFoundation.md) - a
/// partial-failure-tolerant batch, never an all-or-nothing transaction. One malformed scan in a batch does
/// not roll back the others; each item goes through the identical single-scan logic SubmitScanCommand uses
/// (including its own ClientScanId idempotency check).
/// </summary>
public sealed record SyncScanCommandsCommand(Guid DeviceId, Guid SessionId, IReadOnlyCollection<SyncScanCommandItem> Items)
    : ICommand<IReadOnlyCollection<SyncScanResultDto>>, IAuditableCommand
{
    public string ModuleName => "RfDevice";
    public string EntityName => "RfScanCommand";
    public string Action => "Sync";
    public string? EntityId => DeviceId.ToString();
}

public sealed class SyncScanCommandsCommandValidator : AbstractValidator<SyncScanCommandsCommand>
{
    public SyncScanCommandsCommandValidator()
    {
        RuleFor(x => x.DeviceId).NotEmpty();
        RuleFor(x => x.SessionId).NotEmpty();
    }
}

public sealed class SyncScanCommandsCommandHandler(
    IRfScanCommandRepository scanCommandRepository, IRfDeviceSessionRepository sessionRepository, IBarcodeService barcodeService,
    IUnitOfWork unitOfWork, IPublisher publisher, ICurrentUserContext currentUser)
    : IRequestHandler<SyncScanCommandsCommand, IReadOnlyCollection<SyncScanResultDto>>
{
    public async Task<IReadOnlyCollection<SyncScanResultDto>> Handle(SyncScanCommandsCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to sync Scan Commands.");

        var session = await sessionRepository.GetByIdAsync(request.SessionId, cancellationToken)
            ?? throw new EntityNotFoundException("RfDeviceSession", request.SessionId);

        session.EnsureBelongsToCompany(companyId);

        if (session.Status != RfDeviceSessionStatus.Active)
        {
            throw new BusinessRuleViolationException("RF_DEVICE_SESSION_NOT_ACTIVE", "Scans can only be synced into an Active Session.");
        }

        var results = new List<SyncScanResultDto>();
        var dispatchedCommands = new List<RfScanCommandAggregate>();

        foreach (var item in request.Items)
        {
            var existing = await scanCommandRepository.GetByClientScanIdAsync(request.DeviceId, item.ClientScanId, cancellationToken);
            if (existing is not null)
            {
                results.Add(new SyncScanResultDto(item.ClientScanId, existing.Id, existing.Status.ToString(), existing.FailureReason));
                continue;
            }

            var scanCommand = RfScanCommandAggregate.Receive(
                currentUser.TenantId, companyId, request.DeviceId, request.SessionId, item.ClientScanId, item.RawValue,
                item.Symbology, item.TargetEntityType, item.TargetEntityId, currentUser.UserId);

            await ScanCommandParser.ParseAndTransitionAsync(scanCommand, item.Symbology, barcodeService, currentUser.UserId, cancellationToken);

            scanCommandRepository.Add(scanCommand);
            dispatchedCommands.Add(scanCommand);
            results.Add(new SyncScanResultDto(item.ClientScanId, scanCommand.Id, scanCommand.Status.ToString(), scanCommand.FailureReason));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        foreach (var scanCommand in dispatchedCommands)
        {
            await RfScanCommandDispatchPublisher.PublishIfDispatchedAsync(scanCommand, publisher, cancellationToken);
        }

        return results;
    }
}
