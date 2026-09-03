using ERP.Modules.Identity.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Identity.IntegrationTests;

/// <summary>
/// SQLite in-memory stands in for SQL Server in integration tests (testing-standard.md: use a Test
/// Database, never Production). Owned-collection/rowversion mapping is exercised the same way EF
/// Core would generate it for SQL Server; the connection is kept open for the test's lifetime so the
/// in-memory database is not dropped between operations.
/// </summary>
public sealed class IdentityDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public IdentityDbContext Context { get; }

    public IdentityDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<IdentityDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new IdentityDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
