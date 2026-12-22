namespace ShopFlow.Contracts;

public sealed record OrderStatusChanged : IntegrationEvent
{
    public Guid OrderId { get; init; }
    public string PreviousStatus { get; init; } = string.Empty;
    public string CurrentStatus { get; init; } = string.Empty;
}
