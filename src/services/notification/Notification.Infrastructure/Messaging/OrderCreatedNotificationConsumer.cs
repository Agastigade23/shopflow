using MassTransit;
using Notification.Application.Abstractions;
using Notification.Infrastructure.Storage;
using ShopFlow.Contracts;

namespace Notification.Infrastructure.Messaging;

public sealed class OrderCreatedNotificationConsumer(
    INotificationService notifications, OrderNotificationContextStore contexts) : IConsumer<OrderCreated>
{
    public async Task Consume(ConsumeContext<OrderCreated> context)
    {
        await contexts.SaveAsync(context.Message, context.CancellationToken);
        await notifications.NotifyAsync(context.Message, context.CancellationToken);
    }
}
