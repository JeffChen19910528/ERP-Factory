using ERP.Modules.Workflow.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Workflow.IntegrationTests;

public sealed class WorkflowDbContextFactory : IDisposable
{
    private readonly SqliteConnection _connection;

    public WorkflowDbContext Context { get; }

    public WorkflowDbContextFactory()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<WorkflowDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new WorkflowDbContext(options);
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}
