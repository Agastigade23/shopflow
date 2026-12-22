using Payment.Application.Abstractions;
using Payment.Domain;
using ShopFlow.Contracts;

namespace Payment.Application.Services;

public sealed class PaymentProcessor(
    IPaymentRepository payments,
    IPaymentGateway gateway,
    TimeProvider timeProvider) : IPaymentProcessor
{
    public async Task<PaymentTransaction?> ProcessAsync(
        OrderCreated order,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(order);

        if (await payments.ExistsForOrderAsync(order.OrderId, cancellationToken))
        {
            return null;
        }

        var result = order.Total <= 0m
            ? PaymentGatewayResult.Declined("The order total must be greater than zero.")
            : await gateway.ChargeAsync(
                new PaymentGatewayRequest(order.OrderId, order.Total, order.Currency),
                cancellationToken);

        var processedAt = timeProvider.GetUtcNow();
        var payment = result.Succeeded
            ? PaymentTransaction.Complete(order.OrderId, order.UserId, order.Total, order.Currency, processedAt)
            : PaymentTransaction.Fail(
                order.OrderId,
                order.UserId,
                order.Total,
                order.Currency,
                result.FailureReason ?? string.Empty,
                processedAt);

        payments.Add(payment);
        return payment;
    }
}
