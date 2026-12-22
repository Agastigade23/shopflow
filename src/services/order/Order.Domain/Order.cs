namespace Order.Domain;

public sealed class Order
{
    private Order()
    {
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public OrderStatus Status { get; private set; }
    public List<OrderLine> Items { get; private set; } = [];
    public ShippingAddress ShippingAddress { get; private set; } = null!;
    public decimal Total { get; private set; }
    public string Currency { get; private set; } = "USD";
    public DateTimeOffset CreatedAt { get; private set; }
    public string? FailureReason { get; private set; }

    public static Order Create(
        Guid userId,
        IReadOnlyCollection<OrderLine> items,
        ShippingAddress shippingAddress,
        DateTimeOffset createdAt,
        string currency)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(userId, Guid.Empty);
        ArgumentNullException.ThrowIfNull(items);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);
        if (items.Count == 0)
        {
            throw new ArgumentException("An order must contain at least one item.", nameof(items));
        }

        ArgumentNullException.ThrowIfNull(shippingAddress);
        var order = new Order
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Items = [.. items],
            ShippingAddress = shippingAddress,
            Currency = currency.Trim().ToUpperInvariant(),
            CreatedAt = createdAt,
            Status = OrderStatus.Pending,
        };
        order.Total = decimal.Round(order.Items.Sum(item => item.LineTotal), 2, MidpointRounding.ToEven);
        return order;
    }

    public bool TryMarkProcessing(string reason)
    {
        if (Status is not (OrderStatus.Pending or OrderStatus.Processing))
        {
            return false;
        }

        if (Status == OrderStatus.Processing)
        {
            return false;
        }

        Status = OrderStatus.Processing;
        FailureReason = reason;
        return true;
    }

    public bool TryCompletePayment(decimal amount, string currency)
    {
        if (Status is not (OrderStatus.Pending or OrderStatus.Processing))
        {
            return false;
        }

        if (amount != Total || !string.Equals(currency, Currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The payment does not match the order total.");
        }

        Status = OrderStatus.Completed;
        FailureReason = null;
        return true;
    }

    public bool TryFailPayment(string reason)
    {
        if (Status is not (OrderStatus.Pending or OrderStatus.Processing))
        {
            return false;
        }

        Status = OrderStatus.Failed;
        FailureReason = string.IsNullOrWhiteSpace(reason) ? "Payment failed." : reason.Trim();
        return true;
    }
}
