using ERP.Modules.WarehouseManagement.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.WarehouseManagement.IntegrationTests;

public sealed class WarehouseManagementDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public WarehouseManagementDbContext Context { get; }

    public WarehouseManagementDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<WarehouseManagementDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new WarehouseManagementDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
