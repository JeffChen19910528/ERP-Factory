using ERP.Modules.Organization.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Organization.IntegrationTests;

public sealed class OrganizationDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public OrganizationDbContext Context { get; }

    public OrganizationDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<OrganizationDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new OrganizationDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
