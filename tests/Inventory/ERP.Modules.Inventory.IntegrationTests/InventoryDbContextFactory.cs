using ERP.Modules.Inventory.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Inventory.IntegrationTests;

public sealed class InventoryDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public InventoryDbContext Context { get; }

    public InventoryDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new InventoryDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
