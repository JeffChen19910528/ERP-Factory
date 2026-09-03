using ERP.Modules.Tax.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Tax.IntegrationTests;

public sealed class TaxDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public TaxDbContext Context { get; }

    public TaxDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<TaxDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new TaxDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
