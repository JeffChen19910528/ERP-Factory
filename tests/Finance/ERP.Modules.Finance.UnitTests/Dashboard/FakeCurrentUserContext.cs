using ERP.SharedKernel.Context;

namespace ERP.Modules.Finance.UnitTests.Dashboard;

/// <summary>Mirrors ERP.Modules.Finance.IntegrationTests.FakeCurrentUserContext's own shape, for the
/// Financial Dashboard sprint's own Application-layer handler/provider unit tests (Moq-based, no real HTTP/
/// database). HasPermission is driven by an explicit allow-list so permission-denied paths can be exercised.</summary>
public sealed class FakeCurrentUserContext(Guid tenantId, Guid? companyId, Guid userId, IReadOnlyCollection<string>? permissions = null)
    : ICurrentUserContext
{
    public Guid UserId { get; } = userId;

    public Guid TenantId { get; } = tenantId;

    public Guid? CompanyId { get; } = companyId;

    public string UserName => "test-user";

    public bool IsAuthenticated => true;

    public IReadOnlyCollection<string> Permissions { get; } = permissions ?? [];

    /// <summary>Null (the default) grants every permission - convenient for tests that only care about
    /// company scoping. Pass an explicit collection to exercise permission-denied paths.</summary>
    private readonly IReadOnlyCollection<string>? _explicitPermissions = permissions;

    public bool HasPermission(string permission) => _explicitPermissions is null || _explicitPermissions.Contains(permission);
}
