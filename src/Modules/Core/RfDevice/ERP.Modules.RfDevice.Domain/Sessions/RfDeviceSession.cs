using ERP.Modules.RfDevice.Domain.Sessions.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.RfDevice.Domain.Sessions;

/// <summary>
/// Aggregate Root. One login session of a User on a Device (see
/// docs/specifications/usecases/core/RfDeviceFoundation.md). Online Status is computed at read time from
/// LastHeartbeatAt, never stored as its own field (Business Rule 3) - mirrors Bin's own IsAvailable
/// precedent.
/// </summary>
public sealed class RfDeviceSession : CompanyOwnedAggregateRoot<Guid>
{
    public Guid DeviceId { get; private set; }

    public Guid UserId { get; private set; }

    public RfDeviceSessionStatus Status { get; private set; }

    public DateTimeOffset StartedAt { get; private set; }

    public DateTimeOffset? EndedAt { get; private set; }

    public DateTimeOffset LastHeartbeatAt { get; private set; }

    private RfDeviceSession()
    {
    }

    private RfDeviceSession(Guid id, Guid tenantId, Guid companyId, Guid deviceId, Guid userId, DateTimeOffset startedAt, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        DeviceId = deviceId;
        UserId = userId;
        Status = RfDeviceSessionStatus.Active;
        StartedAt = startedAt;
        LastHeartbeatAt = startedAt;
        MarkCreated(createdBy);
    }

    public static RfDeviceSession Login(Guid tenantId, Guid companyId, Guid deviceId, Guid userId, DateTimeOffset now, Guid createdBy)
    {
        if (deviceId == Guid.Empty)
        {
            throw new DomainException("RF_DEVICE_SESSION_DEVICE_REQUIRED", "A Device is required.");
        }

        if (userId == Guid.Empty)
        {
            throw new DomainException("RF_DEVICE_SESSION_USER_REQUIRED", "A User is required.");
        }

        var session = new RfDeviceSession(Guid.NewGuid(), tenantId, companyId, deviceId, userId, now, createdBy);

        session.RaiseDomainEvent(new RfDeviceSessionStarted(session.Id, tenantId, companyId, deviceId, userId));

        return session;
    }

    /// <summary>Called both by an explicit Logout and by a new Login superseding this Session (Business
    /// Rule 2) - the reason is not distinguished on the Session itself, only via which caller invoked
    /// it.</summary>
    public void End(Guid actorId, DateTimeOffset now)
    {
        if (Status != RfDeviceSessionStatus.Active)
        {
            return;
        }

        Status = RfDeviceSessionStatus.Ended;
        EndedAt = now;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfDeviceSessionEnded(Id, DeviceId));
    }

    public void RecordHeartbeat(DateTimeOffset now, Guid actorId)
    {
        if (Status != RfDeviceSessionStatus.Active)
        {
            throw new BusinessRuleViolationException("RF_DEVICE_SESSION_NOT_ACTIVE", "Only an Active Session can record a heartbeat.");
        }

        LastHeartbeatAt = now;
        MarkUpdated(actorId);
        RaiseDomainEvent(new RfDeviceSessionHeartbeatRecorded(Id, now));
    }

    public bool IsOnline(DateTimeOffset now, TimeSpan threshold) =>
        Status == RfDeviceSessionStatus.Active && now - LastHeartbeatAt <= threshold;
}
