namespace ERP.Modules.Identity.Application.Contracts;

/// <summary>
/// Resolves the effective permission codes granted by a set of Role ids. Permission/Role catalog is
/// owned by the Permission module - Identity reaches it only through its public REST API
/// (module-boundary-standard.md: "Another module may only access through Public API"), implemented
/// in Infrastructure via an HTTP client against GET /api/v1/core/permissions/resolve.
/// </summary>
public interface IUserPermissionResolver
{
    Task<IReadOnlyCollection<string>> ResolveAsync(IReadOnlyCollection<Guid> roleIds, CancellationToken cancellationToken = default);
}
