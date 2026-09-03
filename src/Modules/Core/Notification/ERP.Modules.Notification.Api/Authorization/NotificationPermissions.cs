namespace ERP.Modules.Notification.Api.Authorization;

/// <summary>
/// Authorization policy codes used by Notification Api controllers, as compile-time constants instead of
/// repeated string literals (each is also the permission code stored by the Permission module's catalog).
/// </summary>
public static class NotificationPermissions
{
    public const string NotificationAdmin = "Notification.Admin";
    public const string NotificationRead = "Notification.Read";
    public const string NotificationSend = "Notification.Send";
}
