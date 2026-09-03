using ERP.Modules.RfDevice.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.RfDevice.IntegrationTests;

public sealed class RfDeviceDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public RfDeviceDbContext Context { get; }

    public RfDeviceDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<RfDeviceDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new RfDeviceDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
