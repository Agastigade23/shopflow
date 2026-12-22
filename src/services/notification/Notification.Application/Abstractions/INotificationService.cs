using ShopFlow.Contracts;

namespace Notification.Application.Abstractions;

public interface INotificationService
{
    Task NotifyAsync(OrderCreated message, CancellationToken cancellationToken);
    Task NotifyAsync(PaymentCompleted message, CancellationToken cancellationToken);
    Task NotifyAsync(PaymentFailed message, CancellationToken cancellationToken);
    Task NotifyAsync(OrderStatusChanged message, CancellationToken cancellationToken);
}
