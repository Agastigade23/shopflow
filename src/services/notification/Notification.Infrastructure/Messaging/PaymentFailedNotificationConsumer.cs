using MassTransit;
using Notification.Application.Abstractions;
using ShopFlow.Contracts;

namespace Notification.Infrastructure.Messaging;

public sealed class PaymentFailedNotificationConsumer(INotificationService notifications)
    : IConsumer<PaymentFailed>
{
    public Task Consume(ConsumeContext<PaymentFailed> context) =>
        notifications.NotifyAsync(context.Message, context.CancellationToken);
}
