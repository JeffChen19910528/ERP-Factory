using ERP.Modules.Attachment.Domain.Attachments;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Attachment.Infrastructure.Persistence;

public sealed class AttachmentDbContext(DbContextOptions<AttachmentDbContext> options) : DbContext(options)
{
    public DbSet<AttachmentFile> Attachments => Set<AttachmentFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("attachment");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AttachmentDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
