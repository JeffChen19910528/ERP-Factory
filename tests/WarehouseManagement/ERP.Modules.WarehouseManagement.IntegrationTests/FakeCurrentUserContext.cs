using ERP.SharedKernel.Context;

namespace ERP.Modules.WarehouseManagement.IntegrationTests;

public sealed class FakeCurrentUserContext(Guid tenantId, Guid? companyId, Guid userId, string userName) : ICurrentUserContext
{
    public Guid UserId { get; } = userId;

    public Guid TenantId { get; } = tenantId;

    public Guid? CompanyId { get; } = companyId;

    public string UserName { get; } = userName;

    public bool IsAuthenticated => true;

    public IReadOnlyCollection<string> Permissions => [];

    public bool HasPermission(string permission) => true;
}
