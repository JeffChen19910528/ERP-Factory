using ERP.Modules.Barcode.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Barcode.IntegrationTests;

public sealed class BarcodeDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public BarcodeDbContext Context { get; }

    public BarcodeDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<BarcodeDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new BarcodeDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
