using ERP.Modules.Attachment.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Attachment.IntegrationTests;

public sealed class AttachmentDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public AttachmentDbContext Context { get; }

    public AttachmentDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AttachmentDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new AttachmentDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
