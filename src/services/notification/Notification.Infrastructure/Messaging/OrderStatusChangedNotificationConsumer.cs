using MassTransit;
using Notification.Application.Abstractions;
using ShopFlow.Contracts;

namespace Notification.Infrastructure.Messaging;

public sealed class OrderStatusChangedNotificationConsumer(INotificationService notifications)
    : IConsumer<OrderStatusChanged>
{
    public Task Consume(ConsumeContext<OrderStatusChanged> context) =>
        notifications.NotifyAsync(context.Message, context.CancellationToken);
}
