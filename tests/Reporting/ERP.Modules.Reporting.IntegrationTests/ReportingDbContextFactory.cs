using ERP.Modules.Reporting.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Reporting.IntegrationTests;

public sealed class ReportingDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public ReportingDbContext Context { get; }

    public ReportingDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ReportingDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new ReportingDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
