using ERP.Modules.RfDevice.Domain.Devices.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.RfDevice.Domain.Devices;

/// <summary>
/// Aggregate Root. A physical RF handheld device (see
/// docs/specifications/usecases/core/RfDeviceFoundation.md). Barcode never owns business data, and neither
/// does this aggregate - AssignedToUserId/AssignedToWarehouseId are plain, unvalidated Guids (Business Rule
/// 8), never cross-module foreign keys.
/// </summary>
public sealed class RfDevice : CompanyOwnedAggregateRoot<Guid>
{
    public string DeviceCode { get; private set; } = null!;

    public RfDeviceType DeviceType { get; private set; }

    public RfDeviceStatus Status { get; private set; }

    public string? SerialNumber { get; private set; }

    public string? Remark { get; private set; }

    public Guid? AssignedToUserId { get; private set; }

    public Guid? AssignedToWarehouseId { get; private set; }

    private RfDevice()
    {
    }

    private RfDevice(Guid id, Guid tenantId, Guid companyId, string deviceCode, RfDeviceType deviceType, string? serialNumber, string? remark, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        DeviceCode = deviceCode;
        DeviceType = deviceType;
        Status = RfDeviceStatus.Registered;
        SerialNumber = serialNumber;
        Remark = remark;
        MarkCreated(createdBy);
    }

    public static RfDevice Register(Guid tenantId, Guid companyId, string deviceCode, RfDeviceType deviceType, string? serialNumber, string? remark, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(deviceCode))
        {
            throw new DomainException("RF_DEVICE_CODE_REQUIRED", "Device Code is required.");
        }

        var device = new RfDevice(Guid.NewGuid(), tenantId, companyId, deviceCode.Trim().ToUpperInvariant(), deviceType, serialNumber?.Trim(), remark?.Trim(), createdBy);

        device.RaiseDomainEvent(new RfDeviceRegistered(device.Id, tenantId, companyId, device.DeviceCode, deviceType));

        return device;
    }

    public void Update(string? serialNumber, string? remark, Guid actorId)
    {
        SerialNumber = serialNumber?.Trim();
        Remark = remark?.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfDeviceUpdated(Id));
    }

    public void Activate(Guid actorId) => ChangeStatus(RfDeviceStatus.Active, actorId);

    public void Deactivate(Guid actorId) => ChangeStatus(RfDeviceStatus.Inactive, actorId);

    public void Retire(Guid actorId) => ChangeStatus(RfDeviceStatus.Retired, actorId);

    public void AssignToUser(Guid userId, Guid actorId)
    {
        EnsureNotRetired();
        AssignedToUserId = userId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfDeviceAssigned(Id, AssignedToUserId, AssignedToWarehouseId));
    }

    public void AssignToWarehouse(Guid warehouseId, Guid actorId)
    {
        EnsureNotRetired();
        AssignedToWarehouseId = warehouseId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfDeviceAssigned(Id, AssignedToUserId, AssignedToWarehouseId));
    }

    public void Unassign(Guid actorId)
    {
        AssignedToUserId = null;
        AssignedToWarehouseId = null;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfDeviceUnassigned(Id));
    }

    private void ChangeStatus(RfDeviceStatus newStatus, Guid actorId)
    {
        if (Status == RfDeviceStatus.Retired)
        {
            throw new BusinessRuleViolationException("RF_DEVICE_RETIRED", "A Retired device can no longer change Status.");
        }

        if (Status == newStatus)
        {
            return;
        }

        Status = newStatus;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfDeviceStatusChanged(Id, newStatus));
    }

    private void EnsureNotRetired()
    {
        if (Status == RfDeviceStatus.Retired)
        {
            throw new BusinessRuleViolationException("RF_DEVICE_RETIRED", "A Retired device cannot be assigned.");
        }
    }
}
