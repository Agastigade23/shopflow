namespace ShopFlow.Contracts;

public sealed record PaymentCompleted : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public Guid PaymentId { get; init; }
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "USD";
}
