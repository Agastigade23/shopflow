namespace Payment.Domain;

/// <summary>
/// The single payment outcome recorded for an order. One order has at most one transaction,
/// which is what makes payment processing idempotent by order ID.
/// </summary>
public sealed class PaymentTransaction
{
    public const int MaxFailureReasonLength = 500;

    private PaymentTransaction()
    {
    }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid UserId { get; private set; }
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = "USD";
    public PaymentStatus Status { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTimeOffset ProcessedAt { get; private set; }

    public static PaymentTransaction Complete(
        Guid orderId,
        Guid userId,
        decimal amount,
        string currency,
        DateTimeOffset processedAt)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(amount, 0m);
        return Create(orderId, userId, amount, currency, PaymentStatus.Completed, null, processedAt);
    }

    public static PaymentTransaction Fail(
        Guid orderId,
        Guid userId,
        decimal amount,
        string currency,
        string reason,
        DateTimeOffset processedAt)
    {
        var normalizedReason = string.IsNullOrWhiteSpace(reason) ? "Payment failed." : reason.Trim();
        if (normalizedReason.Length > MaxFailureReasonLength)
        {
            normalizedReason = normalizedReason[..MaxFailureReasonLength];
        }

        return Create(orderId, userId, amount, currency, PaymentStatus.Failed, normalizedReason, processedAt);
    }

    private static PaymentTransaction Create(
        Guid orderId,
        Guid userId,
        decimal amount,
        string currency,
        PaymentStatus status,
        string? failureReason,
        DateTimeOffset processedAt)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(orderId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);

        return new PaymentTransaction
        {
            Id = Guid.NewGuid(),
            OrderId = orderId,
            UserId = userId,
            Amount = decimal.Round(amount, 2, MidpointRounding.ToEven),
            Currency = currency.Trim().ToUpperInvariant(),
            Status = status,
            FailureReason = failureReason,
            ProcessedAt = processedAt,
        };
    }
}
