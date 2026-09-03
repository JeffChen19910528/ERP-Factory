using ERP.Modules.RfDevice.Domain.ScanCommands.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.RfDevice.Domain.ScanCommands;

/// <summary>
/// Aggregate Root. A single scanned value submitted by a Device, tracked from Received through Parsed/
/// Failed to Dispatched (see docs/specifications/usecases/core/RfDeviceFoundation.md). RF owns no business
/// data - this aggregate only owns its own scan-execution/tracking record; ParsedFields are copied from
/// Barcode Foundation's own Parse result, never validated against or written back to any other module.
/// "RF only dispatches commands": reaching Dispatched only raises a domain event - no other module is ever
/// called from this aggregate or its handlers (Business Rule 7).
/// </summary>
public sealed class RfScanCommand : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<RfScanCommandField> _parsedFields = [];

    public Guid DeviceId { get; private set; }

    public Guid SessionId { get; private set; }

    public Guid ClientScanId { get; private set; }

    public string RawValue { get; private set; } = null!;

    public RfScanSymbology Symbology { get; private set; }

    public string? TargetEntityType { get; private set; }

    /// <summary>Additive (Business Rule 9, docs/specifications/usecases/warehouse/PutAway.md) - without
    /// this, a scan could say what kind of entity it targets but never which one, insufficient for a
    /// consumer to correlate a scan back to one specific record.</summary>
    public Guid? TargetEntityId { get; private set; }

    public RfScanCommandStatus Status { get; private set; }

    public string? FailureReason { get; private set; }

    public IReadOnlyCollection<RfScanCommandField> ParsedFields => _parsedFields.AsReadOnly();

    private RfScanCommand()
    {
    }

    private RfScanCommand(
        Guid id, Guid tenantId, Guid companyId, Guid deviceId, Guid sessionId, Guid clientScanId, string rawValue,
        RfScanSymbology symbology, string? targetEntityType, Guid? targetEntityId, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        DeviceId = deviceId;
        SessionId = sessionId;
        ClientScanId = clientScanId;
        RawValue = rawValue;
        Symbology = symbology;
        TargetEntityType = targetEntityType;
        TargetEntityId = targetEntityId;
        Status = RfScanCommandStatus.Received;
        MarkCreated(createdBy);
    }

    public static RfScanCommand Receive(
        Guid tenantId, Guid companyId, Guid deviceId, Guid sessionId, Guid clientScanId, string rawValue,
        RfScanSymbology symbology, string? targetEntityType, Guid? targetEntityId, Guid createdBy)
    {
        if (deviceId == Guid.Empty)
        {
            throw new DomainException("RF_SCAN_COMMAND_DEVICE_REQUIRED", "A Device is required.");
        }

        if (sessionId == Guid.Empty)
        {
            throw new DomainException("RF_SCAN_COMMAND_SESSION_REQUIRED", "A Session is required.");
        }

        if (string.IsNullOrWhiteSpace(rawValue))
        {
            throw new DomainException("RF_SCAN_COMMAND_RAW_VALUE_REQUIRED", "A scanned Raw Value is required.");
        }

        var command = new RfScanCommand(
            Guid.NewGuid(), tenantId, companyId, deviceId, sessionId, clientScanId, rawValue.Trim(), symbology,
            targetEntityType?.Trim(), targetEntityId, createdBy);

        command.RaiseDomainEvent(new RfScanCommandReceived(command.Id, tenantId, companyId, deviceId, sessionId));

        return command;
    }

    /// <summary>Called once Barcode Foundation's Parse succeeds - copies its returned fields, then
    /// immediately transitions to Dispatched (Business Rule 7 - dispatch is not a separate human/scheduled
    /// step, it follows a successful parse automatically).</summary>
    public void MarkParsedAndDispatched(IReadOnlyDictionary<string, string> parsedFields, Guid actorId)
    {
        EnsureReceived();

        _parsedFields.Clear();
        foreach (var (key, value) in parsedFields)
        {
            _parsedFields.Add(new RfScanCommandField(Id, key, value));
        }

        Status = RfScanCommandStatus.Parsed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfScanCommandParsed(Id));

        Status = RfScanCommandStatus.Dispatched;
        RaiseDomainEvent(new RfScanCommandDispatched(Id, TenantId, CompanyId, TargetEntityType));
    }

    public void MarkFailed(string failureReason, Guid actorId)
    {
        EnsureReceived();

        Status = RfScanCommandStatus.Failed;
        FailureReason = failureReason;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfScanCommandFailed(Id, failureReason));
    }

    private void EnsureReceived()
    {
        if (Status != RfScanCommandStatus.Received)
        {
            throw new BusinessRuleViolationException("RF_SCAN_COMMAND_ALREADY_PROCESSED", "This Scan Command has already been processed.");
        }
    }
}
