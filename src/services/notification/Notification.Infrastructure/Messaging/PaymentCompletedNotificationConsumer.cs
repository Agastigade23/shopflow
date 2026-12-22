using MassTransit;
using Notification.Application.Abstractions;
using ShopFlow.Contracts;

namespace Notification.Infrastructure.Messaging;

public sealed class PaymentCompletedNotificationConsumer(INotificationService notifications)
    : IConsumer<PaymentCompleted>
{
    public Task Consume(ConsumeContext<PaymentCompleted> context) =>
        notifications.NotifyAsync(context.Message, context.CancellationToken);
}
