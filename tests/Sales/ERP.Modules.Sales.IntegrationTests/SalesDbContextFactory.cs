using ERP.Modules.Sales.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Sales.IntegrationTests;

public sealed class SalesDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public SalesDbContext Context { get; }

    public SalesDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<SalesDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new SalesDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
