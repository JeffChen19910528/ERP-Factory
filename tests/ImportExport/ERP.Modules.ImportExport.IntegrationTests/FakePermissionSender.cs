using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Permission.Application.Catalog.Queries.GetPermissionCatalog;
using ERP.Modules.Permission.Application.Roles.Commands.GrantPermission;
using ERP.Modules.Permission.Application.Roles.Commands.RevokePermission;
using ERP.Modules.Permission.Application.Roles.Dtos;
using ERP.Modules.Permission.Application.Roles.Queries.SearchRoles;
using MediatR;
using Moq;

namespace ERP.Modules.ImportExport.IntegrationTests;

/// <summary>
/// A hand-rolled in-memory stand-in for Permission's real MediatR handlers (which require Permission's own
/// SQL Server-backed DbContext, out of scope for an ImportExport-module test) - mirrors exactly how
/// Reporting Engine's own end-to-end test faked its data-provider boundary (FakeAuditLikeProvider) rather
/// than standing up another module's full persistence stack. Maintains a mutable Role -> granted
/// PermissionCode set so RolePermissionAssignmentImportProvider's Grant/Revoke round-trip is provably real
/// within this test, not just mocked to always succeed.
/// </summary>
public sealed class FakePermissionSender
{
    private readonly Dictionary<Guid, RoleFixture> _rolesById = [];
    private readonly HashSet<string> _permissionCatalog;

    public FakePermissionSender(IEnumerable<(Guid Id, string Code)> roles, IEnumerable<string> permissionCatalog)
    {
        foreach (var (id, code) in roles)
        {
            _rolesById[id] = new RoleFixture(id, code, []);
        }

        _permissionCatalog = permissionCatalog.ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public bool HasGrant(Guid roleId, string permissionCode) => _rolesById[roleId].Grants.Contains(permissionCode);

    public ISender Build()
    {
        var mock = new Mock<ISender>();

        mock.Setup(s => s.Send(It.IsAny<SearchRolesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SearchRolesQuery _, CancellationToken _) =>
            {
                var dtos = _rolesById.Values
                    .Select(r => new RoleDto(r.Id, r.Code, r.Code, null, false, "Active", r.Grants.ToList()))
                    .ToList();
                return new PagedResult<RoleDto>(dtos, 1, 200, dtos.Count);
            });

        mock.Setup(s => s.Send(It.IsAny<GetPermissionCatalogQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetPermissionCatalogQuery _, CancellationToken _) =>
                (IReadOnlyCollection<PermissionDefinitionDto>)_permissionCatalog
                    .Select(code => new PermissionDefinitionDto(Guid.NewGuid(), code, "Sales", "Order", "Read", null, "Active"))
                    .ToList());

        mock.Setup(s => s.Send(It.IsAny<GrantPermissionCommand>(), It.IsAny<CancellationToken>()))
            .Returns((GrantPermissionCommand command, CancellationToken _) =>
            {
                _rolesById[command.RoleId].Grants.Add(command.PermissionCode);
                return Task.CompletedTask;
            });

        mock.Setup(s => s.Send(It.IsAny<RevokePermissionCommand>(), It.IsAny<CancellationToken>()))
            .Returns((RevokePermissionCommand command, CancellationToken _) =>
            {
                _rolesById[command.RoleId].Grants.Remove(command.PermissionCode);
                return Task.CompletedTask;
            });

        return mock.Object;
    }

    private sealed record RoleFixture(Guid Id, string Code, HashSet<string> Grants);
}
