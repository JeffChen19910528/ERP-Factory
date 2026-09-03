using ERP.Modules.ImportExport.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.ImportExport.IntegrationTests;

public sealed class ImportExportDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public ImportExportDbContext Context { get; }

    public ImportExportDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ImportExportDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new ImportExportDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
