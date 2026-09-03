using ERP.Modules.Currency.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Currency.IntegrationTests;

public sealed class CurrencyDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public CurrencyDbContext Context { get; }

    public CurrencyDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<CurrencyDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new CurrencyDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
