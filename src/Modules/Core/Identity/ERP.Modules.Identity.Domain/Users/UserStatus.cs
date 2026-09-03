namespace ERP.Modules.Identity.Domain.Users;

/// <summary>Lifecycle per specifications/core/User.md: Created -> Activated -> Locked/Unlocked -> Disabled -> Archived.</summary>
public enum UserStatus
{
    PendingActivation = 1,
    Active = 2,
    Locked = 3,
    Disabled = 4,
    Archived = 5
}
