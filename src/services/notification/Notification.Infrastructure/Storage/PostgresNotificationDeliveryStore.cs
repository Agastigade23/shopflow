using Npgsql;
using Notification.Domain;

namespace Notification.Infrastructure.Storage;

/// <summary>Serializes delivery attempts across worker instances and records accepted sends per channel.</summary>
public sealed class PostgresNotificationDeliveryStore(NpgsqlDataSource database)
{
    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""
            SELECT pg_advisory_xact_lock(734892156);
            CREATE TABLE IF NOT EXISTS notification_order_context (
                order_id uuid PRIMARY KEY,
                payload jsonb NOT NULL
            );
            CREATE TABLE IF NOT EXISTS notification_deliveries (
                order_id uuid NOT NULL,
                kind text NOT NULL,
                channel text NOT NULL,
                source_event_id uuid NOT NULL,
                accepted_at timestamptz NOT NULL DEFAULT now(),
                PRIMARY KEY (order_id, kind, channel)
            );
            """, connection, transaction);
        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DeliverOnceAsync(NotificationMessage message, string channel,
        Func<CancellationToken, Task> send, CancellationToken cancellationToken)
    {
        await using var connection = await database.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);
        var key = $"{message.OrderId}:{message.Kind}:{channel}";
        await using (var lockCommand = new NpgsqlCommand(
            "SELECT pg_advisory_xact_lock(hashtextextended(@key, 0))", connection, transaction))
        {
            lockCommand.Parameters.AddWithValue("key", key);
            await lockCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await using (var check = new NpgsqlCommand("""
            SELECT EXISTS (SELECT 1 FROM notification_deliveries
            WHERE order_id = @order AND kind = @kind AND channel = @channel)
            """, connection, transaction))
        {
            check.Parameters.AddWithValue("order", message.OrderId);
            check.Parameters.AddWithValue("kind", message.Kind.ToString());
            check.Parameters.AddWithValue("channel", channel);
            if ((bool)(await check.ExecuteScalarAsync(cancellationToken))!)
            {
                await transaction.CommitAsync(cancellationToken);
                return;
            }
        }

        await send(cancellationToken);
        await using (var insert = new NpgsqlCommand("""
            INSERT INTO notification_deliveries (order_id, kind, channel, source_event_id)
            VALUES (@order, @kind, @channel, @event)
            """, connection, transaction))
        {
            insert.Parameters.AddWithValue("order", message.OrderId);
            insert.Parameters.AddWithValue("kind", message.Kind.ToString());
            insert.Parameters.AddWithValue("channel", channel);
            insert.Parameters.AddWithValue("event", message.SourceEventId);
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }
}
