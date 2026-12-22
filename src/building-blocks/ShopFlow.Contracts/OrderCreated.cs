namespace ShopFlow.Contracts;

public sealed record OrderCreated : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public Guid UserId { get; init; }
    public decimal Total { get; init; }
    public string Currency { get; init; } = "USD";
    public IReadOnlyList<OrderItem> Items { get; init; } = [];
}

public sealed record OrderItem
{
    public string ProductId { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
}
