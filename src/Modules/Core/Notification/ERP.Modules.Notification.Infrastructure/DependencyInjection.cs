using ERP.Modules.Notification.Application.Notifications.Contracts;
using ERP.Modules.Notification.Domain.Notifications;
using ERP.Modules.Notification.Infrastructure.Dispatch;
using ERP.Modules.Notification.Infrastructure.Persistence;
using ERP.Modules.Notification.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Notification.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<NotificationDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("Notification") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "notification")));

        services.AddScoped<IUnitOfWork, NotificationUnitOfWork>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationDispatcher, ChannelNotificationDispatcher>();

        foreach (var channel in new[] { NotificationChannel.Email, NotificationChannel.Sms, NotificationChannel.Push, NotificationChannel.Teams, NotificationChannel.Slack })
        {
            services.AddSingleton<IChannelSender>(provider =>
                new LoggingChannelSender(channel, provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<LoggingChannelSender>>()));
        }

        services.AddHttpClient<IChannelSender, WebhookChannelSender>();

        return services;
    }
}
