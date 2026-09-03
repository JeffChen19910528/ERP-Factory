using ERP.SharedKernel.Context;

namespace ERP.Modules.Dashboard.IntegrationTests;

/// <summary>Minimal ICurrentUserContext test double - no module's Infrastructure.Security is referenced here (out of scope to touch), mirroring how other modules' integration tests fake this port.</summary>
public sealed class FakeCurrentUserContext(Guid tenantId, Guid userId, IReadOnlyCollection<string>? permissions = null) : ICurrentUserContext
{
    public Guid UserId { get; } = userId;

    public Guid TenantId { get; } = tenantId;

    public Guid? CompanyId => null;

    public string UserName => "test-user";

    public bool IsAuthenticated => true;

    public IReadOnlyCollection<string> Permissions { get; } = permissions ?? [];

    public bool HasPermission(string permission) => Permissions.Contains(permission);
}
