using ERP.Modules.Notification.Domain.Notifications;
using ERP.Modules.Notification.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Xunit;
using NotificationEntity = global::ERP.Modules.Notification.Domain.Notifications.Notification;

namespace ERP.Modules.Notification.IntegrationTests;

public class NotificationRepositoryTests : IDisposable
{
    private readonly NotificationDbContextFactory _factory = new();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTripAggregate()
    {
        var repository = new NotificationRepository(_factory.Context);
        var tenantId = Guid.NewGuid();

        var notification = NotificationEntity.Create(tenantId, "user@example.com", NotificationChannel.Email, "Subject", "Body", ActorId);
        repository.Add(notification);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloaded = await repository.GetByIdAsync(notification.Id);

        reloaded.Should().NotBeNull();
        reloaded!.Recipient.Should().Be("user@example.com");
        reloaded.Status.Should().Be(NotificationStatus.Pending);
    }

    [Fact]
    public async Task GetRetryableAsync_Should_ReturnOnly_PendingUnderMaxAttempts()
    {
        var repository = new NotificationRepository(_factory.Context);
        var tenantId = Guid.NewGuid();

        var retryable = NotificationEntity.Create(tenantId, "a@example.com", NotificationChannel.Email, "S", "B", ActorId);
        retryable.MarkFailed("timeout");

        var deadLettered = NotificationEntity.Create(tenantId, "b@example.com", NotificationChannel.Email, "S", "B", ActorId);
        for (var i = 0; i < NotificationEntity.MaxAttempts; i++)
        {
            deadLettered.MarkFailed("timeout");
        }

        var sent = NotificationEntity.Create(tenantId, "c@example.com", NotificationChannel.Email, "S", "B", ActorId);
        sent.MarkSent();

        repository.Add(retryable);
        repository.Add(deadLettered);
        repository.Add(sent);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var result = await repository.GetRetryableAsync();

        result.Should().ContainSingle(n => n.Recipient == "a@example.com");
    }

    public void Dispose() => _factory.Dispose();
}
