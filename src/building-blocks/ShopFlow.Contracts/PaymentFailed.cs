namespace ShopFlow.Contracts;

public sealed record PaymentFailed : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string Reason { get; init; } = string.Empty;
    public bool Retryable { get; init; }
}
