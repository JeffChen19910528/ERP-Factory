using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Audit.Application.AuditLogs.Dtos;
using ERP.Modules.Audit.Application.AuditLogs.Queries.SearchAuditLogs;
using ERP.Modules.Reporting.Application.AuditLogProvider;
using FluentAssertions;
using MediatR;
using Moq;
using Xunit;

namespace ERP.Modules.Reporting.IntegrationTests;

/// <summary>
/// Proves the Reporting Engine's one demonstration provider actually returns real (seeded, here mocked at
/// the MediatR boundary since Audit's own repository isn't referenced directly - see
/// AuditLogReportDataProvider's doc comment for the module-boundary reasoning) Audit data through the
/// generic ReportDataResult shape.
/// </summary>
public class AuditLogReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();

    private static AuditLogDto BuildEntry(string actor, DateTimeOffset occurredAt) =>
        new(Guid.NewGuid(), null, Guid.NewGuid(), actor, "Reporting", "ReportDefinition", Guid.NewGuid().ToString(), "Create", occurredAt);

    [Fact]
    public async Task GetDataAsync_Should_ReturnRows_FromAuditSearchQuery()
    {
        var entries = new List<AuditLogDto>
        {
            BuildEntry("Alice", new DateTimeOffset(2026, 1, 10, 0, 0, 0, TimeSpan.Zero)),
            BuildEntry("Bob", new DateTimeOffset(2026, 1, 12, 0, 0, 0, TimeSpan.Zero))
        };

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<SearchAuditLogsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<AuditLogDto>(entries, 1, 200, entries.Count));

        var provider = new AuditLogReportDataProvider(sender.Object);

        var result = await provider.GetDataAsync(TenantId, new Dictionary<string, string>());

        result.Columns.Should().Contain("ActorName");
        result.Rows.Should().HaveCount(2);
        result.Rows.Select(r => r["ActorName"]).Should().Contain(["Alice", "Bob"]);
    }

    [Fact]
    public async Task GetDataAsync_Should_FilterByFromDateAndToDate()
    {
        var entries = new List<AuditLogDto>
        {
            BuildEntry("Alice", new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)),
            BuildEntry("Bob", new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero))
        };

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<SearchAuditLogsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<AuditLogDto>(entries, 1, 200, entries.Count));

        var provider = new AuditLogReportDataProvider(sender.Object);

        var parameters = new Dictionary<string, string> { ["fromDate"] = "2026-03-01", ["toDate"] = "2026-12-31" };
        var result = await provider.GetDataAsync(TenantId, parameters);

        result.Rows.Should().ContainSingle();
        result.Rows.Single()["ActorName"].Should().Be("Bob");
    }

    [Fact]
    public async Task GetSchemaAsync_Should_DeclareColumnsAndParameters()
    {
        var provider = new AuditLogReportDataProvider(Mock.Of<ISender>());

        var schema = await provider.GetSchemaAsync();

        schema.Columns.Should().Contain(c => c.Name == "ActorName");
        schema.Parameters.Should().Contain(p => p.Name == "entityName");
    }
}
