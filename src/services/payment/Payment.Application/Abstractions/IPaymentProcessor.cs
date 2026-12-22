using Payment.Domain;
using ShopFlow.Contracts;

namespace Payment.Application.Abstractions;

public interface IPaymentProcessor
{
    /// <summary>
    /// Charges the order and stages the resulting <see cref="PaymentTransaction"/> on the repository
    /// (the caller commits it). Returns <c>null</c> when the order already has a payment,
    /// which makes redelivered or duplicate <c>OrderCreated</c> events harmless.
    /// </summary>
    Task<PaymentTransaction?> ProcessAsync(OrderCreated order, CancellationToken cancellationToken);
}
