using MassTransit;
using Notification.Application.Abstractions;
using ShopFlow.Contracts;

namespace Notification.Infrastructure.Messaging;

public sealed class OrderStatusChangedNotificationConsumer(INotificationService notifications)
    : IConsumer<OrderStatusChanged>
{
    public Task Consume(ConsumeContext<OrderStatusChanged> context)
    {
        // Payment events already notify customers of these terminal transitions.
        if (context.Message.CurrentStatus is "Completed" or "Failed")
            return Task.CompletedTask;

        return notifications.NotifyAsync(context.Message, context.CancellationToken);
    }
}
