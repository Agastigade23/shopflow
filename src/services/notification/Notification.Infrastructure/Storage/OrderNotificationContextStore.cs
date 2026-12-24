using System.Text.Json;
using Npgsql;
using ShopFlow.Contracts;

namespace Notification.Infrastructure.Storage;

/// <summary>Stores the order snapshot so later payment events can use the same customer and items.</summary>
public sealed class OrderNotificationContextStore(NpgsqlDataSource database)
{
    public async Task SaveAsync(OrderCreated order, CancellationToken cancellationToken)
    {
        if (order.OrderId == Guid.Empty || order.UserId == Guid.Empty ||
            string.IsNullOrWhiteSpace(order.CustomerEmail) || order.ShippingAddress is null)
            throw new InvalidOperationException("Order notification is missing customer or shipping details. Create the order with a fresh sign-in.");

        await using var command = database.CreateCommand("""
            INSERT INTO notification_order_context (order_id, payload)
            VALUES (@id, @payload::jsonb) ON CONFLICT (order_id) DO NOTHING
            """);
        command.Parameters.AddWithValue("id", order.OrderId);
        command.Parameters.AddWithValue("payload", JsonSerializer.Serialize(order));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<OrderCreated> GetAsync(Guid orderId, CancellationToken cancellationToken)
    {
        await using var command = database.CreateCommand(
            "SELECT payload::text FROM notification_order_context WHERE order_id = @id");
        command.Parameters.AddWithValue("id", orderId);
        var json = await command.ExecuteScalarAsync(cancellationToken) as string;
        return json is null
            ? throw new InvalidOperationException($"Order notification context is not available for {orderId}.")
            : JsonSerializer.Deserialize<OrderCreated>(json)
                ?? throw new InvalidOperationException("Invalid order notification context.");
    }
}
