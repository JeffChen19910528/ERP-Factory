# Permission Module

Owns `Role` and the platform-wide `PermissionDefinition` catalog (docs/standards/security-standard.md: RBAC + Permission-Based, format `Module.Resource.Action`).

## Implemented

- **PermissionDefinition** (catalog): `Register`/`Deprecate`. Not tenant-scoped — each module registers its permission codes once at the platform level; Roles then grant them per Tenant. Code segments validated (no dots inside Module/Resource/Action) so `Code` always reconstructs cleanly as `Module.Resource.Action`.
- **Role**: Create/Update/Disable/Enable/Archive, GrantPermission/RevokePermission (only permissions that exist in the catalog can be granted — "metadata before hardcoding", docs/product/PRODUCT.md). System roles cannot be disabled or archived.
- **Public API for cross-module reads**: `GET /api/v1/core/permissions/resolve?roleIds=...` — returns the distinct permission codes granted by a set of Role ids, only counting Active roles. This is what Identity's `HttpUserPermissionResolver` calls on login/refresh (docs/standards/module-boundary-standard.md: cross-module reads only through the owning module's Public API, never its database).

## Known deviations / deferred items

- No dedicated Role/Permission specification file exists yet (same gap flagged for Tenant in the Identity module) — modeled at the minimum shape docs/standards/security-standard.md and docs/specifications/core/User.md require. Revisit once a formal specification is authored.
- ABAC (mentioned as "Prepare for" in CLAUDE.md/architecture.md) is not implemented — only RBAC/PBAC via Role → Permission grants.
- Not yet implemented: Frontend admin pages (Role management, permission catalog browser, "what-if" permission simulation), Dashboard, Reports, Excel/CSV import-export of role assignments.

## Self-review (Definition of Done)

- Architecture: Domain has zero infrastructure references; `GrantPermissionCommandHandler` validates against the catalog repository before mutating the aggregate — the aggregate itself has no knowledge of the catalog's existence (keeps the two aggregates independent, one transaction per aggregate per docs/standards/module-boundary-standard.md).
- Database: `permission` schema, unique indexes on `Role(TenantId, Code)`, `PermissionDefinition.Code`, `RolePermission(RoleId, PermissionCode)`. Soft delete via query filter; RowVersion nullable at the DB level for the same cross-provider reason documented in the Identity module.
- Security: every endpoint requires `[Authorize(Policy = "Permission.*")]` except the resolve endpoint, which only requires authentication (it backs the login flow itself, before the caller has any permissions to check).
- Testing: 18 unit tests (Role/PermissionDefinition business rules + ResolvePermissionsQueryHandler with Moq) + 3 integration tests (SQLite-backed Role repository round-trip including the owned `RolePermission` collection). All pass.
- Migration: `InitialCreate` generated (Role, RolePermission, PermissionDefinition tables under the `permission` schema).
- No TODO/FIXME/stub left in source.
