using ERP.Modules.PriceList.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.PriceList.IntegrationTests;

public sealed class PriceListDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public PriceListDbContext Context { get; }

    public PriceListDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<PriceListDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new PriceListDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
