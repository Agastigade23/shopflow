using MassTransit;
using Npgsql;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Notification.Application.Abstractions;
using Notification.Infrastructure.Messaging;
using Notification.Infrastructure.Senders;
using Notification.Infrastructure.Storage;
using ShopFlow.BuildingBlocks.Messaging;

namespace Notification.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddNotificationInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("NotificationDb")
            ?? throw new InvalidOperationException("ConnectionStrings:NotificationDb is required.");
        services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
        services.AddSingleton<PostgresNotificationDeliveryStore>();
        services.AddSingleton<OrderNotificationContextStore>();
        services.AddHostedService<NotificationDatabaseInitializer>();
        services.AddMemoryCache();
        services.AddSingleton<IProcessedEventStore, InMemoryProcessedEventStore>();
        services.AddHttpClient();
        services.AddSingleton<INotificationSender, ExternalNotificationSender>();
        // Consumer class names must stay unique across services: MassTransit derives the queue name
        // from them, and two services sharing a queue would split events instead of each receiving all.
        services.AddShopFlowMessaging(configuration, registration =>
        {
            registration.AddConsumer<OrderCreatedNotificationConsumer>();
            registration.AddConsumer<PaymentCompletedNotificationConsumer>();
            registration.AddConsumer<PaymentFailedNotificationConsumer>();
            registration.AddConsumer<OrderStatusChangedNotificationConsumer>();
            registration.AddConfigureEndpointsCallback((_, _, endpoint) =>
            {
                endpoint.UseMessageRetry(retry =>
                    retry.Exponential(5, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(5)));
            });
        });

        return services;
    }
}
