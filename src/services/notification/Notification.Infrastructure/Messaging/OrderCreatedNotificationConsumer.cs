using MassTransit;
using Notification.Application.Abstractions;
using ShopFlow.Contracts;

namespace Notification.Infrastructure.Messaging;

public sealed class OrderCreatedNotificationConsumer(INotificationService notifications)
    : IConsumer<OrderCreated>
{
    public Task Consume(ConsumeContext<OrderCreated> context) =>
        notifications.NotifyAsync(context.Message, context.CancellationToken);
}
