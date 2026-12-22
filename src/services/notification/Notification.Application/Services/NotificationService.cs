using Notification.Application.Abstractions;
using Notification.Domain;
using ShopFlow.Contracts;

namespace Notification.Application.Services;

/// <summary>
/// Turns integration events into notifications. Delivery is at-least-once: an event is marked as
/// processed only after the sender succeeds, so a failed send is retried rather than lost, and a
/// redelivered event that was already sent is skipped.
/// </summary>
public sealed class NotificationService(
    INotificationSender sender,
    IProcessedEventStore processedEvents) : INotificationService
{
    public Task NotifyAsync(OrderCreated message, CancellationToken cancellationToken) =>
        DispatchAsync(NotificationComposer.Compose(Required(message)), cancellationToken);

    public Task NotifyAsync(PaymentCompleted message, CancellationToken cancellationToken) =>
        DispatchAsync(NotificationComposer.Compose(Required(message)), cancellationToken);

    public Task NotifyAsync(PaymentFailed message, CancellationToken cancellationToken) =>
        DispatchAsync(NotificationComposer.Compose(Required(message)), cancellationToken);

    public Task NotifyAsync(OrderStatusChanged message, CancellationToken cancellationToken) =>
        DispatchAsync(NotificationComposer.Compose(Required(message)), cancellationToken);

    private async Task DispatchAsync(NotificationMessage notification, CancellationToken cancellationToken)
    {
        if (await processedEvents.IsProcessedAsync(notification.SourceEventId, cancellationToken))
        {
            return;
        }

        await sender.SendAsync(notification, cancellationToken);
        await processedEvents.MarkProcessedAsync(notification.SourceEventId, cancellationToken);
    }

    private static T Required<T>(T message)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(message);
        return message;
    }
}
