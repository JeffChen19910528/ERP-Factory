using ERP.Modules.Finance.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Finance.IntegrationTests;

public sealed class FinanceDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public FinanceDbContext Context { get; }

    public FinanceDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new FinanceDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
