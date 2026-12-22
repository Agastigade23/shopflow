using System.Text.Json;
using ShopFlow.Contracts;

namespace ShopFlow.Contracts.Tests;

public sealed class IntegrationEventSerializationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public void OrderCreated_serializes_metadata_and_items()
    {
        var message = new OrderCreated
        {
            OrderId = Guid.NewGuid(),
            UserId = Guid.NewGuid(),
            Total = 49.98m,
            Items =
            [
                new OrderItem
                {
                    ProductId = "trail-bottle",
                    Name = "Trail Bottle",
                    Quantity = 2,
                    UnitPrice = 24.99m,
                },
            ],
        };

        var restored = RoundTrip(message);

        AssertMetadata(message, restored);
        Assert.Equal(message.OrderId, restored.OrderId);
        Assert.Equal(message.UserId, restored.UserId);
        Assert.Equal(message.Total, restored.Total);
        Assert.Equal(message.Items, restored.Items);
    }

    [Fact]
    public void PaymentCompleted_serializes_metadata_and_payment_fields()
    {
        var message = new PaymentCompleted
        {
            OrderId = Guid.NewGuid(),
            PaymentId = Guid.NewGuid(),
            Amount = 29.50m,
        };

        var restored = RoundTrip(message);

        AssertMetadata(message, restored);
        Assert.Equal(message.OrderId, restored.OrderId);
        Assert.Equal(message.PaymentId, restored.PaymentId);
        Assert.Equal(message.Amount, restored.Amount);
    }

    [Fact]
    public void PaymentFailed_serializes_metadata_and_failure_fields()
    {
        var message = new PaymentFailed
        {
            OrderId = Guid.NewGuid(),
            Reason = "Payment declined",
            Retryable = true,
        };

        var restored = RoundTrip(message);

        AssertMetadata(message, restored);
        Assert.Equal(message.OrderId, restored.OrderId);
        Assert.Equal(message.Reason, restored.Reason);
        Assert.Equal(message.Retryable, restored.Retryable);
    }

    [Fact]
    public void OrderStatusChanged_serializes_metadata_and_status_fields()
    {
        var message = new OrderStatusChanged
        {
            OrderId = Guid.NewGuid(),
            PreviousStatus = "Pending",
            CurrentStatus = "Completed",
        };

        var restored = RoundTrip(message);

        AssertMetadata(message, restored);
        Assert.Equal(message.OrderId, restored.OrderId);
        Assert.Equal(message.PreviousStatus, restored.PreviousStatus);
        Assert.Equal(message.CurrentStatus, restored.CurrentStatus);
    }

    private static T RoundTrip<T>(T message)
        where T : IntegrationEvent
    {
        var json = JsonSerializer.Serialize(message, JsonOptions);
        return Assert.IsType<T>(JsonSerializer.Deserialize<T>(json, JsonOptions));
    }

    private static void AssertMetadata<T>(T expected, T actual)
        where T : IntegrationEvent
    {
        Assert.NotEqual(Guid.Empty, actual.EventId);
        Assert.NotEqual(Guid.Empty, actual.CorrelationId);
        Assert.Equal(expected.EventId, actual.EventId);
        Assert.Equal(expected.CorrelationId, actual.CorrelationId);
        Assert.Equal(expected.OccurredAt, actual.OccurredAt);
        Assert.Equal(1, actual.Version);
    }
}
