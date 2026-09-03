using ERP.Modules.Supplier.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Supplier.IntegrationTests;

public sealed class SupplierDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public SupplierDbContext Context { get; }

    public SupplierDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<SupplierDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new SupplierDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
