using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ERP.Modules.Attachment.Infrastructure.Persistence;

/// <summary>Design-time only factory so `dotnet ef migrations add` works without the full Host.</summary>
public sealed class AttachmentDbContextFactory : IDesignTimeDbContextFactory<AttachmentDbContext>
{
    public AttachmentDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AttachmentDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost;Database=ERP_Attachment_Design;Trusted_Connection=True;TrustServerCertificate=True;",
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "attachment"));

        return new AttachmentDbContext(optionsBuilder.Options);
    }
}
