using ERP.Modules.Notification.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Notification.IntegrationTests;

public sealed class NotificationDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public NotificationDbContext Context { get; }

    public NotificationDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<NotificationDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new NotificationDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
