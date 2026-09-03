using ERP.Modules.Dashboard.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Dashboard.IntegrationTests;

public sealed class DashboardDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public DashboardDbContext Context { get; }

    public DashboardDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<DashboardDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new DashboardDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
