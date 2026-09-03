using ERP.Modules.Warehouse.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Warehouse.IntegrationTests;

public sealed class WarehouseDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public WarehouseDbContext Context { get; }

    public WarehouseDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<WarehouseDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new WarehouseDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
