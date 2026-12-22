using MassTransit;
using Microsoft.Extensions.Logging;
using Order.Application.Abstractions;
using ShopFlow.Contracts;

namespace Order.Infrastructure.Messaging;

public sealed class PaymentFailedConsumer(
    IOrderRepository orders,
    IPublishEndpoint events,
    ILogger<PaymentFailedConsumer> logger) : IConsumer<PaymentFailed>
{
    public async Task Consume(ConsumeContext<PaymentFailed> context)
    {
        var order = await orders.GetForPaymentAsync(
            context.Message.OrderId,
            context.CancellationToken);
        if (order is null)
        {
            logger.LogError("Payment failure references missing order {OrderId}", context.Message.OrderId);
            throw new InvalidOperationException("The payment references an order that does not exist.");
        }

        var previousStatus = order.Status;
        var changed = context.Message.Retryable
            ? order.TryMarkProcessing(context.Message.Reason)
            : order.TryFailPayment(context.Message.Reason);
        if (!changed)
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
