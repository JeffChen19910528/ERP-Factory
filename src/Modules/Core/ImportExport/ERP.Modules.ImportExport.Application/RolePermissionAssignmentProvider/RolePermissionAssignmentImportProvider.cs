using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.ImportExport.Application.Providers;
using ERP.Modules.ImportExport.Domain.ImportBatches;
using ERP.Modules.Permission.Application.Catalog.Queries.GetPermissionCatalog;
using ERP.Modules.Permission.Application.Roles.Commands.GrantPermission;
using ERP.Modules.Permission.Application.Roles.Commands.RevokePermission;
using ERP.Modules.Permission.Application.Roles.Dtos;
using ERP.Modules.Permission.Application.Roles.Queries.SearchRoles;
using MediatR;

namespace ERP.Modules.ImportExport.Application.RolePermissionAssignmentProvider;

/// <summary>
/// The Import pipeline's one demonstration provider, proving the plugin architecture end-to-end against a
/// platform/Core concept rather than any business module. Chosen per the task brief's scope boundary:
/// Audit Log (the Export demo target) is append-only/immutable and inherently unsuitable for import.
/// Bulk role-to-permission assignment is the least business-specific, most inherently bulk-loadable Core
/// operation available - an administrator wiring up a new Role against dozens of already-registered
/// PermissionDefinition codes is exactly the kind of repetitive, spreadsheet-shaped task this framework
/// exists for, and both Role and PermissionDefinition are Core/platform concepts (module-boundary-standard.md),
/// never Sales/Inventory/Customer/Product.
///
/// Module-boundary reasoning: takes a direct project reference to ERP.Modules.Permission.Application and
/// dispatches Permission's own existing, validated commands/queries (GrantPermissionCommand,
/// RevokePermissionCommand, SearchRolesQuery, GetPermissionCatalogQuery) through the same in-process
/// MediatR ISender every handler in this monorepo already uses - identical reasoning to Reporting's
/// AuditLogReportDataProvider calling Audit's Application layer directly. No SQL, no direct DbContext/table
/// access into Permission's schema.
///
/// Rollback note: every row this provider commits is a pure creation (a brand-new RolePermission grant) -
/// there is no "update" case for this entity, so RollbackCreatedAsync (RevokePermissionCommand) is a
/// complete, lossless reversal. This is why the demo can honestly claim full rollback support, even though
/// the framework overall only guarantees create-rollback, not update-rollback, for providers whose commit
/// can update existing data.
/// </summary>
public sealed class RolePermissionAssignmentImportProvider(ISender sender) : IImportableEntityProvider
{
    public const string Key = "Core.RolePermissionAssignment";

    private const string RoleCodeColumn = "RoleCode";
    private const string PermissionCodeColumn = "PermissionCode";

    public string EntityKey => Key;

    public string DisplayName => "Core - Role Permission Assignment";

    public IReadOnlyList<ImportColumnDefinition> Columns { get; } =
    [
        new(RoleCodeColumn, ImportColumnDataType.String, Required: true),
        new(PermissionCodeColumn, ImportColumnDataType.String, Required: true)
    ];

    public IReadOnlyList<string> NaturalKeyColumns { get; } = [RoleCodeColumn, PermissionCodeColumn];

    public async Task<IReadOnlyList<ImportRowValidationResult>> ValidateAsync(Guid tenantId, IReadOnlyList<ImportRowData> rows, CancellationToken cancellationToken = default)
    {
        var rolesByCode = await GetRolesByCodeAsync(tenantId, cancellationToken);
        var permissionCodes = (await sender.Send(new GetPermissionCatalogQuery(), cancellationToken))
            .Select(p => p.Code)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var results = new List<ImportRowValidationResult>();

        foreach (var row in rows)
        {
            var errors = new List<string>();
            var roleCode = row.Get(RoleCodeColumn)?.Trim();
            var permissionCode = row.Get(PermissionCodeColumn)?.Trim();

            if (string.IsNullOrWhiteSpace(roleCode))
            {
                errors.Add($"{RoleCodeColumn} is required.");
            }

            if (string.IsNullOrWhiteSpace(permissionCode))
            {
                errors.Add($"{PermissionCodeColumn} is required.");
            }

            RoleDto? role = null;
            if (!string.IsNullOrWhiteSpace(roleCode) && !rolesByCode.TryGetValue(roleCode, out role))
            {
                errors.Add($"Role '{roleCode}' does not exist.");
            }

            if (!string.IsNullOrWhiteSpace(permissionCode) && !permissionCodes.Contains(permissionCode))
            {
                errors.Add($"Permission '{permissionCode}' is not registered in the catalog.");
            }

            var isDuplicateWithExisting = role is not null && permissionCode is not null
                && role.Permissions.Contains(permissionCode, StringComparer.OrdinalIgnoreCase);

            results.Add(new ImportRowValidationResult(row.RowNumber, errors, IsDuplicateWithinFile: false, isDuplicateWithExisting));
        }

        return results;
    }

    public async Task<bool> ExistsAsync(Guid tenantId, IReadOnlyDictionary<string, string?> naturalKeyValues, CancellationToken cancellationToken = default)
    {
        var roleCode = naturalKeyValues.GetValueOrDefault(RoleCodeColumn)?.Trim();
        var permissionCode = naturalKeyValues.GetValueOrDefault(PermissionCodeColumn)?.Trim();

        if (string.IsNullOrWhiteSpace(roleCode) || string.IsNullOrWhiteSpace(permissionCode))
        {
            return false;
        }

        var rolesByCode = await GetRolesByCodeAsync(tenantId, cancellationToken);
        return rolesByCode.TryGetValue(roleCode, out var role)
            && role.Permissions.Contains(permissionCode, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<ImportRowCommitResult> CommitRowAsync(Guid tenantId, Guid actorId, ImportRowData row, CancellationToken cancellationToken = default)
    {
        var roleCode = row.Get(RoleCodeColumn)!.Trim();
        var permissionCode = row.Get(PermissionCodeColumn)!.Trim();

        var rolesByCode = await GetRolesByCodeAsync(tenantId, cancellationToken);
        if (!rolesByCode.TryGetValue(roleCode, out var role))
        {
            return new ImportRowCommitResult(row.RowNumber, ImportRowOperation.Failed, null, $"Role '{roleCode}' does not exist.");
        }

        await sender.Send(new GrantPermissionCommand(role.Id, permissionCode), cancellationToken);

        return new ImportRowCommitResult(row.RowNumber, ImportRowOperation.Created, $"{role.Id}:{permissionCode}", null);
    }

    public async Task RollbackCreatedAsync(Guid tenantId, Guid actorId, string entityId, CancellationToken cancellationToken = default)
    {
        var parts = entityId.Split(':', 2);
        if (parts.Length != 2 || !Guid.TryParse(parts[0], out var roleId))
        {
            throw new InvalidOperationException($"'{entityId}' is not a valid RolePermissionAssignment rollback reference.");
        }

        await sender.Send(new RevokePermissionCommand(roleId, parts[1]), cancellationToken);
    }

    private async Task<Dictionary<string, RoleDto>> GetRolesByCodeAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        const int pageSize = 200;
        var page = 1;
        var roles = new Dictionary<string, RoleDto>(StringComparer.OrdinalIgnoreCase);

        while (true)
        {
            var result = await sender.Send(new SearchRolesQuery(tenantId, new PagedQueryParameters { Page = page, PageSize = pageSize }), cancellationToken);

            foreach (var role in result.Items)
            {
                roles[role.Code] = role;
            }

            if (page * pageSize >= result.TotalCount)
            {
                break;
            }

            page++;
        }

        return roles;
    }
}
