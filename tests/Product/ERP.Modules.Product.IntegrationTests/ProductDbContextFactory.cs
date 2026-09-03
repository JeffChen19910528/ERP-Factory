using ERP.Modules.Product.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Product.IntegrationTests;

public sealed class ProductDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public ProductDbContext Context { get; }

    public ProductDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ProductDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new ProductDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
