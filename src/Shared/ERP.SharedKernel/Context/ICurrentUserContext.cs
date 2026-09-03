namespace ERP.SharedKernel.Context;

/// <summary>
/// Resolves the authenticated actor and tenant/company scope for the current request.
/// Implemented in Infrastructure (from JWT claims) and by tests/seed via a fake implementation.
/// </summary>
public interface ICurrentUserContext
{
    Guid UserId { get; }

    Guid TenantId { get; }

    Guid? CompanyId { get; }

    string UserName { get; }

    bool IsAuthenticated { get; }

    IReadOnlyCollection<string> Permissions { get; }

    bool HasPermission(string permission);
}
