using ERP.SharedKernel.Domain;

namespace ERP.Modules.Identity.Domain.Users;

/// <summary>Child entity of User - the Role catalog itself is owned by the Permission module (never referenced here beyond Id).</summary>
public sealed class UserRole : Entity<Guid>
{
    public Guid UserId { get; private set; }

    public Guid RoleId { get; private set; }

    public DateTimeOffset AssignedAt { get; private set; }

    public Guid AssignedBy { get; private set; }

    private UserRole()
    {
    }

    internal UserRole(Guid userId, Guid roleId, Guid assignedBy)
        : base(Guid.NewGuid())
    {
        UserId = userId;
        RoleId = roleId;
        AssignedBy = assignedBy;
        AssignedAt = DateTimeOffset.UtcNow;
    }
}
