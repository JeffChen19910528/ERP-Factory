using ERP.Modules.Attachment.Domain.Attachments;
using ERP.BuildingBlocks.Persistence;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Attachment.Infrastructure.Persistence;

public sealed class AttachmentDbContext(DbContextOptions<AttachmentDbContext> options, ICurrentUserContext? currentUser = null)
    : TenantScopedDbContext(options, currentUser)
{
    public DbSet<AttachmentFile> Attachments => Set<AttachmentFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("attachment");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AttachmentDbContext).Assembly);
        ApplyTenantIsolation(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }
}
