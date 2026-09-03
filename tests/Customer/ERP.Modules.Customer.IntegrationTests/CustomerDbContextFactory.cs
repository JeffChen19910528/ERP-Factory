using ERP.Modules.Customer.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Customer.IntegrationTests;

public sealed class CustomerDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public CustomerDbContext Context { get; }

    public CustomerDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<CustomerDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new CustomerDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
