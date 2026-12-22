using MassTransit;
using Microsoft.Extensions.Logging;
using Payment.Application.Abstractions;
using Payment.Domain;
using ShopFlow.Contracts;

namespace Payment.Infrastructure.Messaging;

/// <summary>
/// Consumes <see cref="OrderCreated"/>, records exactly one payment per order, and publishes the
/// result. The payment row and the outgoing event are committed together through the EF outbox;
/// the unique index on <c>OrderId</c> backs the idempotency check against concurrent duplicates.
/// </summary>
public sealed class OrderCreatedConsumer(
    IPaymentProcessor processor,
    IPaymentRepository payments,
    IPublishEndpoint events,
    ILogger<OrderCreatedConsumer> logger) : IConsumer<OrderCreated>
{
    public async Task Consume(ConsumeContext<OrderCreated> context)
    {
        var order = context.Message;
        var payment = await processor.ProcessAsync(order, context.CancellationToken);
        if (payment is null)
        {
            logger.LogInformation(
                "Order {OrderId} already has a payment; ignoring duplicate OrderCreated event {EventId}",
                order.OrderId,
                order.EventId);
            return;
        }

        if (payment.Status == PaymentStatus.Completed)
        {
            await events.Publish(new PaymentCompleted
            {
                CorrelationId = order.CorrelationId,
                OrderId = payment.OrderId,
                PaymentId = payment.Id,
                Amount = payment.Amount,
                Currency = payment.Currency,
            }, context.CancellationToken);
        }
        else
        {
            await events.Publish(new PaymentFailed
            {
                CorrelationId = order.CorrelationId,
                OrderId = payment.OrderId,
                Reason = payment.FailureReason ?? "Payment failed.",
                Retryable = false,
            }, context.CancellationToken);
        }

        await payments.SaveChangesAsync(context.CancellationToken);
        logger.LogInformation(
            "Payment {PaymentId} for order {OrderId} finished with status {Status}",
            payment.Id,
            payment.OrderId,
            payment.Status);
    }
}
