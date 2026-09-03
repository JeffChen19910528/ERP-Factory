using ERP.Modules.Notification.Domain.Notifications;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;

namespace ERP.Modules.Notification.UnitTests.Domain;

public class NotificationTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static global::ERP.Modules.Notification.Domain.Notifications.Notification CreateNotification() =>
        global::ERP.Modules.Notification.Domain.Notifications.Notification.Create(
            TenantId, "user@example.com", NotificationChannel.Email, "Subject", "Body", ActorId);

    [Fact]
    public void Create_Should_CreatePendingNotification()
    {
        var notification = CreateNotification();

        notification.Status.Should().Be(NotificationStatus.Pending);
        notification.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "NotificationCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_RecipientMissing()
    {
        var act = () => global::ERP.Modules.Notification.Domain.Notifications.Notification.Create(
            TenantId, " ", NotificationChannel.Email, "Subject", "Body", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "NOTIFICATION_RECIPIENT_REQUIRED");
    }

    [Fact]
    public void MarkSent_Should_TransitionToSent()
    {
        var notification = CreateNotification();

        notification.MarkSent();

        notification.Status.Should().Be(NotificationStatus.Sent);
        notification.SentAt.Should().NotBeNull();
    }

    [Fact]
    public void MarkSent_Should_Throw_When_NotPending()
    {
        var notification = CreateNotification();
        notification.MarkSent();

        var act = () => notification.MarkSent();

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "NOTIFICATION_INVALID_TRANSITION");
    }

    [Fact]
    public void MarkFailed_Should_StayPending_When_UnderMaxAttempts()
    {
        var notification = CreateNotification();

        notification.MarkFailed("smtp timeout");

        notification.Status.Should().Be(NotificationStatus.Pending);
        notification.Attempts.Should().Be(1);
        notification.CanRetry().Should().BeTrue();
    }

    [Fact]
    public void MarkFailed_Should_DeadLetter_When_MaxAttemptsReached()
    {
        var notification = CreateNotification();

        for (var i = 0; i < global::ERP.Modules.Notification.Domain.Notifications.Notification.MaxAttempts; i++)
        {
            notification.MarkFailed("smtp timeout");
        }

        notification.Status.Should().Be(NotificationStatus.DeadLettered);
        notification.CanRetry().Should().BeFalse();
        notification.DomainEvents.Should().Contain(e => e.GetType().Name == "NotificationDeadLettered");
    }
}
