using ERP.Modules.Purchase.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Purchase.IntegrationTests;

public sealed class PurchaseDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public PurchaseDbContext Context { get; }

    public PurchaseDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<PurchaseDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new PurchaseDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
