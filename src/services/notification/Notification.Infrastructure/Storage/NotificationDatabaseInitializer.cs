using Microsoft.Extensions.Hosting;

namespace Notification.Infrastructure.Storage;

public sealed class NotificationDatabaseInitializer(PostgresNotificationDeliveryStore store) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => store.InitializeAsync(cancellationToken);
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
