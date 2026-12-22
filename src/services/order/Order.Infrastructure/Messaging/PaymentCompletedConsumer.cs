using MassTransit;
using Microsoft.Extensions.Logging;
using Order.Application.Abstractions;
using ShopFlow.Contracts;

namespace Order.Infrastructure.Messaging;

public sealed class PaymentCompletedConsumer(
    IOrderRepository orders,
    IPublishEndpoint events,
    ILogger<PaymentCompletedConsumer> logger) : IConsumer<PaymentCompleted>
{
    public async Task Consume(ConsumeContext<PaymentCompleted> context)
    {
        var order = await orders.GetForPaymentAsync(
            context.Message.OrderId,
            context.CancellationToken);
        if (order is null)
        {
            logger.LogError("Payment completion references missing order {OrderId}", context.Message.OrderId);
            throw new InvalidOperationException("The payment references an order that does not exist.");
        }

        var previousStatus = order.Status;
        if (!order.TryCompletePayment(context.Message.Amount, context.Message.Currency))
        {
            return;
        }

        await events.Publish(new OrderStatusChanged
        {
            OrderId = order.Id,
            PreviousStatus = previousStatus.ToString(),
            CurrentStatus = order.Status.ToString(),
        }, context.CancellationToken);
        await orders.SaveChangesAsync(context.CancellationToken);
    }
}
