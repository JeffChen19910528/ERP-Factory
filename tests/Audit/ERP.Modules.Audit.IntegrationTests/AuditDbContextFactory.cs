using ERP.Modules.Audit.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Audit.IntegrationTests;

public sealed class AuditDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public AuditDbContext Context { get; }

    public AuditDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AuditDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new AuditDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
