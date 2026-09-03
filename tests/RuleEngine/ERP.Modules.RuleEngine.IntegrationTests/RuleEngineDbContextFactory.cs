using ERP.Modules.RuleEngine.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.RuleEngine.IntegrationTests;

public sealed class RuleEngineDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public RuleEngineDbContext Context { get; }

    public RuleEngineDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<RuleEngineDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new RuleEngineDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
