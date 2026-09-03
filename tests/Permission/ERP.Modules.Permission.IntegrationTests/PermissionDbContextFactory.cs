using ERP.Modules.Permission.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Permission.IntegrationTests;

public sealed class PermissionDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public PermissionDbContext Context { get; }

    public PermissionDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<PermissionDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new PermissionDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
